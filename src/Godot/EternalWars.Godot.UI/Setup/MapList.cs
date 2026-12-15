using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>The new-game screen's tabs, in their order: the hand-made maps by <see cref="MapKind"/>, and the random map templates.</summary>
internal enum MapTab
{
    Scenarios,
    RandomMaps,
    Arenas,
    Tournaments,
    Campaign,
}

/// <summary>
/// A map on a tab's list: a hand-made map or a random map template, with its size classes (<see cref="MapSizeClass"/>: a map's one, a
/// template's every supported size, none when unknown).
/// </summary>
internal sealed record MapEntry(string Name, ScenarioChoice? Map, RandomMapChoice? Template, IReadOnlyList<int> Sizes);

/// <summary>
/// The new-game screen's map lists (ADR-201, ADR-204): a toggle button a tab with its map count (an empty tab is still shown: it says how to get
/// its maps), the sort buttons and the size filter, and the tab's maps that pass the filter in the chosen order, one chosen.
/// </summary>
internal sealed class MapList
{
    private readonly Dictionary<MapTab, List<MapEntry>> _entries = Enum.GetValues<MapTab>().ToDictionary(t => t, _ => new List<MapEntry>());
    private readonly Dictionary<MapTab, Button> _tabButtons = [];
    private readonly Dictionary<MapTab, MapEntry> _lastSelected = [];
    private readonly Button _sortByName = new() { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly Button _sortBySize = new() { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly OptionButton _sizeFilter = new() { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly LineEdit _search = new() { PlaceholderText = Texts.Key("maps.search"), ClearButtonEnabled = true };
    private MapListView _view = MapListView.Default;
    private MapTab _tab;

    /// <summary>The tab's maps, a toggle button each.</summary>
    public VBoxContainer List { get; } = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

    /// <summary>The map chosen; null when the tab shows none.</summary>
    public MapEntry? Selected { get; private set; }

    /// <summary>The player chose a map, or a tab or the filter chose another.</summary>
    public event Action<MapEntry>? Chosen;

    /// <summary>The tab shows no map: its name and why it is empty.</summary>
    public event Action<string, string>? NoneShown;

    /// <summary>The player sorted or filtered the lists (ADR-204).</summary>
    public event Action<MapListView>? ViewChanged;

    /// <summary>
    /// Lists the maps and templates on their tabs, sorted and filtered as <paramref name="view"/> says. The first map's tab opens (a map given with
    /// --map comes first, and is chosen if the filter shows it), else the first tab that has maps.
    /// </summary>
    public void Bind(IReadOnlyList<ScenarioChoice> choices, IReadOnlyList<RandomMapChoice> templates, MapListView view)
    {
        _view = view;
        foreach (var choice in choices)
        {
            var size = MapSizeClass.Of(choice.Width, choice.Height);
            _entries[TabOf(choice.Kind)].Add(new MapEntry(choice.Name, choice, null, size is { } s ? [s] : []));
        }

        foreach (var template in templates)
        {
            var tab = template.Tournament ? MapTab.Tournaments : MapTab.RandomMaps;
            _entries[tab].Add(new MapEntry(template.Name, null, template, MapSizeClass.OfTemplate(template.Sizes)));
        }

        _tab = choices.Count > 0 ? TabOf(choices[0].Kind) : Enum.GetValues<MapTab>().FirstOrDefault(t => _entries[t].Count > 0);
        if (choices.Count > 0)
        {
            _lastSelected[_tab] = _entries[_tab][0];
        }
    }

    /// <summary>One toggle button a tab, with its map count.</summary>
    public HBoxContainer Tabs()
    {
        var row = new HBoxContainer();
        var group = new ButtonGroup();
        foreach (var tab in Enum.GetValues<MapTab>())
        {
            var button = new Button
            {
                ToggleMode = true,
                ButtonGroup = group,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = TabTip(tab),
            };
            button.Pressed += () => ShowTab(tab);
            row.AddChild(button);
            _tabButtons[tab] = button;
        }

        ShowTabCounts();
        return row;
    }

    /// <summary>
    /// The sort buttons and the size filter above the list (ADR-204): pressing the active sort again reverses it. The same for every tab; the app
    /// keeps them.
    /// </summary>
    public VBoxContainer Controls()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Row);
        var sort = new HBoxContainer();
        sort.AddThemeConstantOverride("separation", UiSpacing.Gap);
        sort.AddChild(new Label { Text = "Sort" });
        sort.AddChild(_sortByName);
        sort.AddChild(_sortBySize);
        _sortByName.Pressed += () => ChangeView(_view.Pressed(MapSort.Name));
        _sortBySize.Pressed += () => ChangeView(_view.Pressed(MapSort.Size));
        box.AddChild(sort);

        _sizeFilter.AddItem("All sizes", MapListView.AllSizes);
        foreach (var size in Core.Domain.Map.MapSizes.Standard)
        {
            _sizeFilter.AddItem($"{size}×{size}", size);
        }

        _sizeFilter.TooltipText = "Show the maps of one size: a map counts as the smallest size that holds its larger side; a random map template "
                                  + "is listed under every size it supports.";
        _sizeFilter.ItemSelected += index => ChangeView(_view.Filtered(_sizeFilter.GetItemId((int)index)));
        var filter = new HBoxContainer();
        filter.AddThemeConstantOverride("separation", UiSpacing.Gap);
        filter.AddChild(new Label { Text = "Size" });
        filter.AddChild(_sizeFilter);
        box.AddChild(filter);
        box.AddChild(_search);
        _search.TextChanged += _ =>
        {
            ShowTabCounts();
            ShowTab(_tab);
        };
        ShowListControls();
        return box;
    }

    /// <summary>Shows the tab <see cref="Bind"/> chose.</summary>
    public void Open() => ShowTab(_tab);

    private static MapTab TabOf(MapKind kind) => kind switch
    {
        MapKind.Arena => MapTab.Arenas,
        MapKind.Tournament => MapTab.Tournaments,
        MapKind.Campaign => MapTab.Campaign,
        _ => MapTab.Scenarios,
    };

    private static string TabName(MapTab tab) => tab == MapTab.RandomMaps ? "Random maps" : tab.ToString();

    private static string TabTip(MapTab tab) => tab switch
    {
        MapTab.Scenarios => "Hand-made maps played to win: the shipped ones and those saved in the map editor.",
        MapTab.RandomMaps => "A map generated from a template for the players you set up.",
        MapTab.Arenas => "A day to prepare, then one battle decides the game. Not ranked.",
        MapTab.Tournaments => "Two players build up apart, each in a zone of their own, for the length you set; then one battle decides the game. Not ranked.",
        _ => "Story maps: a person starts without a town, a map event favours people, or the map carries campaign variables. Not ranked.",
    };

    /// <summary>What an empty tab says in place of a map.</summary>
    private static string EmptyTab(MapTab tab) => tab switch
    {
        MapTab.Campaign =>
            "No campaign-like maps yet. A map saved in the map editor is listed here when a person starts without a town, a map event "
            + "gives something only to people, or the map keeps or takes campaign variables.",
        MapTab.Arenas => "No arena maps. Make one in the map editor (Conditions, Arena).",
        MapTab.Tournaments => "No tournament maps or templates.",
        MapTab.RandomMaps => "No random map templates.",
        _ => "No maps. Maps saved in the map editor are listed here.",
    };

    /// <summary>Each tab's label with the number of its maps the size filter shows.</summary>
    private void ShowTabCounts()
    {
        foreach (var (tab, button) in _tabButtons)
        {
            button.Text = $"{TabName(tab)} ({Shown(tab).Count})";
        }
    }

    /// <summary>A tab's maps that pass the size filter, in the chosen order (ADR-204).</summary>
    private IReadOnlyList<MapEntry> Shown(MapTab tab) => _view.Arrange(_entries[tab], e => e.Name, e => e.Sizes)
        .Where(e => e.Name.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The sort buttons and the size filter as the view is: the active sort pressed, with its direction.</summary>
    private void ShowListControls()
    {
        var byName = _view.Sort == MapSort.Name;
        _sortByName.SetPressedNoSignal(byName);
        _sortBySize.SetPressedNoSignal(!byName);
        _sortByName.Text = !byName ? "Name" : _view.Reversed ? "Name Z–A" : "Name A–Z";
        _sortBySize.Text = byName ? "Size" : _view.Reversed ? "Large first" : "Small first";
        _sortByName.TooltipText = byName ? "Sorted by name; press again to reverse." : "Sort by name, A–Z.";
        _sortBySize.TooltipText = !byName ? "Sorted by size, then by name; press again to reverse." : "Sort by size, small first, then by name.";
        _sizeFilter.Select(_sizeFilter.GetItemIndex(_view.Size));
    }

    /// <summary>The player sorted or filtered: every tab's list follows (a chosen map the filter hides gives way to the first listed), the app keeps it.</summary>
    private void ChangeView(MapListView view)
    {
        _view = view;
        ShowListControls();
        ShowTabCounts();
        ShowTab(_tab);
        ViewChanged?.Invoke(view);
    }

    /// <summary>
    /// Shows a tab: its maps that pass the size filter as a list in the chosen order, the one last chosen on it (else, or when the filter hides it,
    /// the first listed) chosen again. The map already shown is kept as set up (a new order or filter does not reset its players).
    /// </summary>
    private void ShowTab(MapTab tab)
    {
        _tab = tab;
        _tabButtons[tab].SetPressedNoSignal(true);
        List.ClearChildren(detach: true);
        var group = new ButtonGroup();
        var entries = Shown(tab);
        var chosen = _lastSelected.GetValueOrDefault(tab) is { } last && entries.Contains(last) ? last : (entries is [var first, ..] ? first : null);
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
        NoneShown?.Invoke(
            TabName(tab),
            _entries[tab].Count == 0 ? EmptyTab(tab) : !string.IsNullOrWhiteSpace(_search.Text) ? Texts.Line("maps.no-match") : $"No map on this tab is {_view.Size}×{_view.Size}. Choose another size, or All sizes.");
    }

    private void Select(MapEntry entry)
    {
        Selected = entry;
        _lastSelected[_tab] = entry;
        Chosen?.Invoke(entry);
    }
}
