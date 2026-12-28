using EternalWars.Godot.Shared.Events;
using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Books;
using EternalWars.Godot.UI.Editor.Shell;
using EternalWars.Godot.UI.Editor.Tools;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The object browser (EDIT-1, ADR-253): everything that can be put on the map, by category, with a search, a terrain filter, the
/// Favourites and the Recent list (kept in the editor's settings) and the saved stamps. A click makes an entry the Object tool's
/// choice (<see cref="BrowserChoice"/>); a right click adds it to the favourites or takes it out. The card at the bottom shows the
/// entry under the pointer, or the chosen one: its picture, its footprint, its size and a one-line rule. An entry's picture
/// (ADR-254) is its icon where one exists (a town's crest, a resource, the hero), else its model rendered by
/// <see cref="ThumbnailRenderer"/> when no other entry is drawn alike, else the lettered placeholder: a picture shared by many entries
/// (the dwellings, the mines, every monster) would not tell them apart, the letters of their names do. The list follows the search once
/// typing pauses for <see cref="TypingPause"/> (ADR-540): a word typed builds it once, not once a letter.
/// </summary>
public partial class ObjectBrowser : VBoxContainer
{
    private const string Section = "browser";
    private const string FavouritesKey = "favourites";
    private const string RecentKey = "recent";
    private static string FavouritesHeader => Texts.Line("editor.object-browser.favourites");
    private static string RecentHeader => Texts.Line("editor.object-browser.recent");
    private static string StampsHeader => Texts.Line("editor.object-browser.stamps");

    /// <summary>A picture's side in the list, in pixels.</summary>
    private const int ListPicture = 18;

    /// <summary>The picture's side on the card.</summary>
    private const int CardPicture = 56;

    /// <summary>How many found entries the list shows: more are found by typing more.</summary>
    private const int MaxFound = 60;

    /// <summary>How long typing in the search must pause before the list follows it, in seconds.</summary>
    private const double TypingPause = 0.15;

    private readonly global::Godot.Timer _typing = new() { Name = "Typing", OneShot = true, WaitTime = TypingPause };

    private readonly global::Godot.Timer _saveRecent = new() { OneShot = true, WaitTime = 0.5 };
    private bool _recentChanged;
    private IReadOnlyList<string>? _stamps;
    private IReadOnlyList<BrowserEntry> _matches = [];
    private readonly List<Control> _rows = [];
    private readonly Dictionary<(string Section, string Id), Button> _buttons = [];
    private readonly HashSet<(string Section, string Id)> _used = [];

    private readonly LineEdit _search = new() { PlaceholderText = Texts.Key("editor.object-browser.search"), ClearButtonEnabled = true,
        SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _terrain = new() { TooltipText = Texts.Key("browser.terrain.tip"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ThumbnailRenderer _thumbnails = new() { Name = "Thumbnails" };
    private readonly TextureRect _preview = new()
    {
        CustomMinimumSize = new Vector2(CardPicture, CardPicture), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkBegin,
    };

    private readonly FootprintPicture _picture = new();

    /// <summary>The entry the card shows, so a picture that arrives late goes to the card only while it still shows that entry.</summary>
    private BrowserEntry? _shown;

    /// <summary>The stamp or landscape clicked after the entry chosen last: the card keeps it until another entry is chosen; null for none.</summary>
    private (string Name, Texture2D? Picture, string Detail)? _stamp;
    private readonly Label _name = new() { ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _detail = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Button _favourite = new() { Text = "★", ToggleMode = true, TooltipText = Texts.Key("editor.object-browser.favourite-tip") };

    /// <summary>The headings that are open; the kept lists and the stamps are at the start.</summary>
    private readonly HashSet<string> _open = [FavouritesHeader, RecentHeader, StampsHeader];
    private readonly List<TerrainType> _terrains = [];

    /// <summary>The entry buttons the list shows now (an entry may have several: under Favourites, Recent and its category).</summary>
    private readonly List<(BrowserEntry Entry, Button Button)> _entryButtons = [];

    private BrowserCatalog _catalog = null!;
    private BrowserChoice _choice = null!;
    private EditorSettingsFile _settings = null!;
    private Func<IReadOnlyList<string>> _stampNames = () => [];
    private Action<string> _pasteStamp = _ => { };
    private IReadOnlyList<LandscapeChoice> _landscapes = [];
    private IReadOnlyList<string> _favourites = [];
    private IReadOnlyList<string> _recent = [];
    private TerrainType? _pointed;

    /// <summary>The models (<see cref="ThumbnailRenderer.KeyOf"/>) that two or more entries share.</summary>
    private HashSet<string> _alike = [];

    /// <summary>
    /// Shows <paramref name="catalog"/>; a click chooses through <paramref name="choice"/>, the kept lists are read from and written to
    /// <paramref name="settings"/>; <paramref name="stampNames"/> lists the saved stamps and <paramref name="pasteStamp"/> puts one on
    /// the pointer. The rendered pictures are kept in <paramref name="thumbnailFolder"/> (null: not kept).
    /// </summary>
    public void Bind(
        BrowserCatalog catalog, BrowserChoice choice, EditorSettingsFile settings, Func<IReadOnlyList<string>> stampNames, Action<string> pasteStamp,
        IReadOnlyList<LandscapeChoice> landscapes, string? thumbnailFolder = null)
    {
        _landscapes = landscapes;
        AddChild(_thumbnails);
        _thumbnails.Bind(thumbnailFolder);
        (_catalog, _choice, _settings, _stampNames, _pasteStamp) = (catalog, choice, settings, stampNames, pasteStamp);
        _alike =
        [
            .. catalog.Entries.Select(e => e.Definition is { } d ? ThumbnailRenderer.KeyOf(d) : null).OfType<string>()
                .GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key),
        ];
        _favourites = settings.Get(Section, FavouritesKey, System.Array.Empty<string>()).AsStringArray();
        _recent = settings.Get(Section, RecentKey, System.Array.Empty<string>()).AsStringArray();

        AddChild(_search);
        AddChild(_saveRecent);
        _saveRecent.Timeout += SaveRecent;
        AddChild(_typing);
        _search.TextChanged += _ => _typing.Start(); // from the start again at each letter
        _typing.Timeout += Rebuild;
        _terrain.AddItem(Texts.Line("editor.object-browser.any-terrain"));
        _terrain.AddItem(Texts.Line("editor.object-browser.terrain-pointed"));
        foreach (var terrain in catalog.Entries.SelectMany(e => e.Terrains).Concat(landscapes.SelectMany(s => s.Terrains)).Distinct().Order())
        {
            _terrains.Add(terrain);
            _terrain.AddItem(terrain.Name());
        }

        _terrain.ItemSelected += _ => Rebuild();
        AddChild(_terrain);

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill }.KeepBarRoom();
        scroll.AddChild(_list);
        AddChild(scroll);

        var card = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel };
        var row = new HBoxContainer();
        card.AddChild(row);
        row.AddChild(_preview);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddChild(text);
        var title = new HBoxContainer();
        title.AddChild(_name);
        title.AddChild(_picture);
        title.AddChild(_favourite);
        text.AddChild(title);
        _detail.ThemeTypeVariation = UiTheme.QuietLabel;
        _detail.CustomMinimumSize = UiSizes.Width(UiSizes.BrowserTextWidth);
        text.AddChild(_detail);
        AddChild(card);
        _favourite.WithIcon(UiIcons.Get(UiIcon.FavouriteOff, UiIcons.ButtonSize) ?? PlaceholderIcons.Of("Favourite"), UiIcons.ButtonSize);
        _favourite.Pressed += () =>
        {
            if (_choice.Entry is { } chosen)
            {
                ToggleFavourite(chosen.Id);
            }

            ShowFavouriteIcon();
        };

        this.WhileInTree(() => _choice.Changed += OnChoice, () => _choice.Changed -= OnChoice);
        this.WhileInTree(() => _choice.Placed += OnPlaced, () => _choice.Placed -= OnPlaced);
        Rebuild();
    }

    /// <summary>The terrain of the tile the pointer is over on the map, for the filter that follows it; null leaves the last one.</summary>
    public void PointAt(TerrainType? terrain)
    {
        if (terrain is null || terrain == _pointed)
        {
            return;
        }

        _pointed = terrain;
        if (_terrain.Selected == 1 && _typing.IsStopped())
        {
            Rebuild(terrainChange: true);
        }
    }

    /// <summary>A stamp was saved: the list reads the stamps again.</summary>
    public void RefreshStamps()
    {
        _stamps = null;
        Rebuild();
    }

    private TerrainType? Filter => _terrain.Selected switch
    {
        <= 0 => null,
        1 => _pointed,
        var index => _terrains[index - 2],
    };

    /// <summary>Another entry is the choice: its buttons show it, and the card. The list stays as it is.</summary>
    private void OnChoice()
    {
        foreach (var (entry, button) in _entryButtons)
        {
            var chosen = entry.Id == _choice.Entry?.Id;
            button.SetPressedNoSignal(chosen);
            button.Flat = !chosen;
        }

        ShowEntry();
    }

    /// <summary>The card shows the chosen entry, which the Object tool places, whatever stamp was clicked since (ADR-757).</summary>
    public void ShowEntry()
    {
        _stamp = null;
        ShowCard(_choice.Entry);
    }

    private void OnPlaced(BrowserEntry entry)
    {
        if (_recent.Count > 0 && _recent[0] == entry.Id)
        {
            return; // placed again: the list stays as it is
        }

        _recent = BrowserLists.WithRecent(_recent, entry.Id);
        _recentChanged = true;
        _saveRecent.Start();
        Rebuild();
    }

    /// <summary>The favourite button's star: solid while the chosen entry is a favourite, hollow when not.</summary>
    private void ShowFavouriteIcon()
    {
        if (UiIcons.Get(_favourite.ButtonPressed ? UiIcon.Favourite : UiIcon.FavouriteOff) is { } star)
        {
            _favourite.Icon = star;
        }
    }

    /// <summary>A right click on an entry (ADR-286): the entry is chosen, then this asks for its context menu where the pointer is in the viewport.</summary>
    public event Action<BrowserEntry, Vector2>? EntryMenuRequested;

    /// <summary>Whether the chosen entry is one of the favourites.</summary>
    public bool ChosenIsFavourite => _choice.Entry is { } entry && _favourites.Contains(entry.Id);

    /// <summary>Adds the chosen entry to the favourites, or takes it out (the card's ★ does the same).</summary>
    public void ToggleChosenFavourite()
    {
        if (_choice.Entry is { } entry)
        {
            ToggleFavourite(entry.Id);
            _favourite.SetPressedNoSignal(_favourites.Contains(entry.Id));
            ShowFavouriteIcon();
        }
    }

    private void ToggleFavourite(string id)
    {
        _favourites = BrowserLists.Toggled(_favourites, id);
        _settings.Set(Section, FavouritesKey, _favourites.ToArray());
        Rebuild();
    }

    private void SaveRecent()
    {
        if (_recentChanged)
        {
            _settings.Set(Section, RecentKey, _recent.ToArray());
            _recentChanged = false;
        }
    }

    public override void _ExitTree() => SaveRecent();

    private void Rebuild() => Rebuild(terrainChange: false);

    private void Rebuild(bool terrainChange)
    {
        _typing.Stop();
        var query = _search.Text.Trim();
        var fitting = _catalog.Search(query, Filter);
        if (terrainChange && _matches.SequenceEqual(fitting))
        {
            return;
        }

        _matches = fitting;
        var stamps = _stamps ??= _stampNames();
        _entryButtons.Clear();
        _used.Clear();
        _rows.Clear();
        if (query.Length > 0)
        {
            foreach (var entry in fitting.Take(MaxFound))
            {
                _rows.Add(EntryButton(entry, "", withCategory: true));
            }

            var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            AddLandscapes(words);
            foreach (var stamp in stamps.Where(s => words.All(w => s.Contains(w, StringComparison.OrdinalIgnoreCase))))
            {
                _rows.Add(StampButton(stamp));
            }

            if (fitting.Count > MaxFound)
            {
                _rows.Add(Quiet(Texts.Line("editor.object-browser.more", ("count", fitting.Count - MaxFound))));
            }
            else if (_rows.Count == 0)
            {
                _rows.Add(Quiet(Texts.Line("editor.object-browser.nothing-fits")));
            }
        }
        else
        {
            var suits = fitting.ToHashSet();
            Heading(FavouritesHeader, Known(_favourites, suits), Texts.Line("editor.object-browser.favourites-empty"));
            Heading(RecentHeader, Known(_recent, suits), Texts.Line("editor.object-browser.recent-empty"));
            if (Header(StampsHeader, stamps.Count, Texts.Line("editor.object-browser.stamps-empty")))
            {
                foreach (var stamp in stamps)
                {
                    _rows.Add(StampButton(stamp));
                }
            }

            AddLandscapes([]);
            foreach (var category in Enum.GetValues<BrowserCategory>())
            {
                Heading(BrowserCatalog.NameOf(category), [.. fitting.Where(e => e.Category == category)],
                    Texts.Line("editor.object-browser.no-suits"), grouped: true);
            }
        }

        foreach (var key in _buttons.Keys)
        {
            if (!_used.Contains(key))
            {
                _buttons.Remove(key);
            }
        }

        var keep = _rows.ToHashSet();
        foreach (var old in _list.GetChildren())
        {
            if (old is Control control && !keep.Contains(control))
            {
                _list.RemoveChild(old);
                old.QueueFree();
            }
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];
            if (row.GetParent() is null)
            {
                _list.AddChild(row);
            }

            if (row.GetIndex() != index)
            {
                _list.MoveChild(row, index);
            }
        }

        ShowChosen();
    }

    private List<BrowserEntry> Known(IReadOnlyList<string> ids, HashSet<BrowserEntry> suits) =>
        [.. ids.Select(_catalog.Find).OfType<BrowserEntry>().Where(suits.Contains)];

    /// <summary>A heading with its entries under it while it is open; with <paramref name="grouped"/> each group gets its own line.</summary>
    private void Heading(string title, IReadOnlyList<BrowserEntry> entries, string whenEmpty, bool grouped = false)
    {
        if (!Header(title, entries.Count, whenEmpty))
        {
            return;
        }

        var group = "";
        foreach (var entry in entries)
        {
            if (grouped && entry.Group != group)
            {
                group = entry.Group;
                if (group.Length > 0)
                {
                    _rows.Add(Quiet(group));
                }
            }

            _rows.Add(EntryButton(entry, title, withCategory: !grouped));
        }
    }

    /// <summary>The button that opens and closes a heading, its tooltip saying how many it holds or why none; true when it is open.</summary>
    private bool Header(string title, int count, string whenEmpty)
    {
        var open = _open.Contains(title);
        var header = new Button
        {
            Text = title, Alignment = HorizontalAlignment.Left, ToggleMode = true, ButtonPressed = open,
            TooltipText = Texts.Labelled(title, count > 0 ? $"{count}" : whenEmpty), Disabled = count == 0 && !open, SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        header.WithIcon(open ? UiIcon.ArrowDown : UiIcon.ArrowRight, UiIcons.ButtonSize, keepText: true);
        header.Pressed += () =>
        {
            _ = open ? _open.Remove(title) : _open.Add(title);
            Rebuild();
        };
        _rows.Add(header);
        return open;
    }

    private Button EntryButton(BrowserEntry entry, string section, bool withCategory)
    {
        var key = (section, entry.Id);
        _used.Add(key);
        if (_buttons.TryGetValue(key, out var existing))
        {
            _entryButtons.Add((entry, existing));
            return existing;
        }

        var button = _buttons[key] = new Button
        {
            Text = entry.Name, Alignment = HorizontalAlignment.Left, ClipText = true,
            ToggleMode = true, ButtonPressed = entry.Id == _choice.Entry?.Id, Flat = entry.Id != _choice.Entry?.Id, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = withCategory ? $"{Texts.Shown(entry.Name)} ({Where(entry)})" : entry.Name, // tells the monster Skeleton from the scenery of that name
        };
        button.AddThemeConstantOverride("icon_max_width", ListPicture);
        button.Icon = Picture(entry, ListPicture, texture =>
        {
            if (IsInstanceValid(button))
            {
                button.Icon = texture;
            }

            if (_shown == entry)
            {
                _preview.Texture = texture;
            }
        });
        _entryButtons.Add((entry, button));
        button.Pressed += () => _choice.Choose(entry);
        button.MouseEntered += () => ShowCard(entry);
        button.MouseExited += ShowChosen;
        button.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } press)
            {
                button.AcceptEvent();
                if (_choice.Entry != entry)
                {
                    _choice.Choose(entry);
                }

                EntryMenuRequested?.Invoke(entry, press.GlobalPosition);
            }
        };
        return button;
    }

    /// <summary>
    /// The entry's picture: its icon, else its rendered model when no other entry is drawn alike, else (and until the model is
    /// rendered, when <paramref name="whenRendered"/> gets it) the lettered placeholder, drawn at <paramref name="placeholderSize"/> pixels.
    /// </summary>
    private Texture2D Picture(BrowserEntry entry, int placeholderSize, Action<Texture2D> whenRendered)
    {
        var icon = entry switch
        {
            { Placement: BrowserPlacement.Hero } => UiIcons.Get(UiIcon.Hero, CardPicture),
            { Definition: { Kind: MapObjectKind.Town, Town: { } town } } => Heraldry.Crest(town, CardPicture),
            { Definition: { Kind: MapObjectKind.ResourcePile, Resource: { } resource } } => ResourceIcons.Get(resource, CardPicture),
            { Definition: { Kind: MapObjectKind.Shrine } site } when ShrineRules.IsWarcry(site) => UiIcons.Get(UiIcon.Warcry, CardPicture),
            { Definition: { Kind: MapObjectKind.Shrine } site } when ShrineRules.School(site) is { } school => HeroSpellBook.Emblem(school, CardPicture),
            { Definition: { Kind: MapObjectKind.Shrine } } => UiIcons.Get(UiIcon.SpellBook, CardPicture),
            _ => null,
        };
        var own = entry.Definition is { } definition && ThumbnailRenderer.KeyOf(definition) is { } key && !_alike.Contains(key);
        return icon
            ?? (own ? _thumbnails.Get(entry.Definition!, whenRendered) : null)
            ?? PlaceholderIcons.Of(entry.Name, placeholderSize);
    }

    private void AddLandscapes(string[] words)
    {
        var title = Texts.Line("browser.landscapes");
        var choices = _landscapes.Where(s => Filter is not { } terrain || s.Terrains.Contains(terrain)).ToList();
        if (words.Length == 0 && !Header(title, choices.Count, Texts.Line("browser.landscapes.empty")))
        {
            return;
        }

        foreach (var stamp in choices)
        {
            var terrainNames = string.Join(", ", stamp.Terrains.Select(t => t.Name()));
            var search = $"{title} {stamp.Title} {terrainNames} {stamp.Sites}";
            if (words.All(word => search.Contains(word, StringComparison.OrdinalIgnoreCase)))
            {
                var button = new LandscapeButton();
                button.Bind(stamp, stamp.Terrains[0].Name());
                button.Pressed += () => ChooseStamp(stamp.Title, button.Icon, button.TooltipText);
                _rows.Add(button);
            }
        }
    }

    private Button StampButton(string name)
    {
        var button = new Button
        {
            Text = name, Icon = PlaceholderIcons.Of(name, ListPicture), Alignment = HorizontalAlignment.Left, ClipText = true, Flat = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = Texts.Line("editor.object-browser.stamp-tip", ("stamp", name)),
        };
        button.AddThemeConstantOverride("icon_max_width", ListPicture);
        button.Pressed += () =>
        {
            _pasteStamp(name);
            ChooseStamp(name, PlaceholderIcons.Of(name, CardPicture), Texts.Line("editor.object-browser.stamp-detail"));
        };
        return button;
    }

    /// <summary>A stamp or landscape was clicked: the card keeps it. Pointing at one leaves the card, since its tooltip says all of it (ADR-757).</summary>
    private void ChooseStamp(string name, Texture2D? picture, string detail)
    {
        _stamp = (name, picture, detail);
        ShowChosen();
    }

    /// <summary>The card shows what was chosen last: a stamp, else the entry.</summary>
    private void ShowChosen()
    {
        if (_stamp is not { } stamp)
        {
            ShowCard(_choice.Entry);
            return;
        }

        _picture.Show(null);
        (_shown, _preview.Texture) = (null, stamp.Picture);
        _name.Text = stamp.Name;
        _detail.Text = stamp.Detail;
        _favourite.Visible = false;
    }

    /// <summary>The card shows <paramref name="entry"/>: its picture, its footprint, where it belongs, its size and its rule.</summary>
    private void ShowCard(BrowserEntry? entry)
    {
        _shown = entry;
        _preview.Texture = entry is null ? null : Picture(entry, CardPicture, texture =>
        {
            if (_shown == entry)
            {
                _preview.Texture = texture;
            }
        });
        _picture.Show(entry?.Footprint);
        _favourite.Visible = entry is not null && entry == _choice.Entry;
        _favourite.SetPressedNoSignal(entry is not null && _favourites.Contains(entry.Id));
        ShowFavouriteIcon();
        if (entry is null)
        {
            _name.Text = Texts.Key("editor.object-browser.nothing-chosen");
            _detail.Text = Texts.Key("editor.object-browser.nothing-chosen-tip");
            return;
        }

        var footprint = entry.Footprint;
        var where = Where(entry);
        var size = $"{footprint.Width} × {footprint.Height}" + (footprint.HasVisit && footprint.OccupiedCells.Count > 1
            ? ", " + Texts.Line("editor.object-browser.entered") : "");
        var terrains = entry.Terrains.Count > 0 ? "\n" + Texts.Line("editor.object-browser.terrains",
            ("terrains", string.Join(", ", entry.Terrains.Select(t => t.NameInSentence())))) : "";
        _name.Text = entry.Name;
        _detail.Text = $"{where} · {size}\n{entry.Rule}{terrains}";
    }

    /// <summary>An entry's category, and its group when it has one: "Monsters, Haven".</summary>
    private static string Where(BrowserEntry entry) =>
        entry.Group.Length > 0 ? $"{BrowserCatalog.NameOf(entry.Category)}, {entry.Group}" : BrowserCatalog.NameOf(entry.Category);

    private static Label Quiet(string text)
    {
        return new Label
        {
            Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.BrowserTextWidth), ThemeTypeVariation = UiTheme.QuietLabel,
        };
    }


    /// <summary>A footprint drawn as its cells: the blocked ones dark, the entrance light, the free ones of its box only outlined.</summary>
    private sealed partial class FootprintPicture : Control
    {
        private const float Side = 28;
        private Footprint? _footprint;

        public FootprintPicture() => CustomMinimumSize = new Vector2(Side, Side);

        public void Show(Footprint? footprint)
        {
            Visible = footprint is not null;
            _footprint = footprint;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_footprint is not { } footprint)
            {
                return;
            }

            var cell = MathF.Floor(Mathf.Min(Side / footprint.Width, Side / footprint.Height));
            var origin = new Vector2((Size.X - (cell * footprint.Width)) / 2, (Size.Y - (cell * footprint.Height)) / 2);
            for (var y = 0; y < footprint.Height; y++)
            {
                for (var x = 0; x < footprint.Width; x++)
                {
                    DrawRect(new Rect2(origin + new Vector2(x * cell, y * cell), new Vector2(cell - 1, cell - 1)), UiTheme.BorderDim, filled: false);
                }
            }

            foreach (var (dx, dy, kind) in footprint.OccupiedCells)
            {
                var colour = kind switch
                {
                    FootprintCell.Visit => UiTheme.BorderBright,
                    FootprintCell.Adjacent => Shared.Map.Palette.ForTint(new(TintKind.Adjacent)),
                    _ => UiTheme.Border,
                };
                DrawRect(new Rect2(origin + new Vector2(dx * cell, dy * cell), new Vector2(cell - 1, cell - 1)), colour);
            }
        }
    }
}
