using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The hero list (ADR-309): one entry per hero of the listed player, a column growing with the heroes, no heading. An entry is the hero's
/// portrait, by default as tall as a town picture (<see cref="UiSizes.ListPictureHeight"/>, ADR-553), and two thin upright bars,
/// movement left (green) and mana (blue); the selected hero's entry is framed in the player's colour.
/// The name goes to the status bar on hover, and a card beside the list (<see cref="HeroHoverCard"/>) gives the numbers, the four stats and
/// the army, except of the selected hero, whose own panel shows them (ADR-757). Clicking one selects it (the app centres the map on it).
/// </summary>
public partial class HeroListPanel : BoxContainer
{
    /// <summary>The portrait's side in an entry: a town picture's height in the town list (ADR-553).</summary>
    public const int PortraitSize = UiSizes.ListPictureHeight;

    internal int PortraitSide { get; init; } = PortraitSize;

    /// <summary>The portrait's margin inside the entry's rim, as the town list's picture's.</summary>
    private const int PortraitInset = UiSizes.ListPictureInset;

    private const int BarWidth = 6;

    private readonly HeroHoverCard _card = new();
    private GameSession _session = null!;
    private Func<PlayerId> _listed = null!;
    private HeroId? _selected;
    private HeroId? _hovered;
    private readonly Dictionary<HeroId, ListEntry> _entries = [];
    private bool _refreshing;
    private RefreshScheduler? _refresh;

    public HeroListPanel()
    {
        Vertical = true;
        AddThemeConstantOverride("separation", UiSpacing.Cell);
        AddChild(_card); // on its own (top level): the column leaves it out
    }

    public event Action<HeroId>? HeroSelected;

    /// <summary>The hover card opens to the left of the list: the list is on the screen's right (the mirrored layout).</summary>
    public bool CardToLeft { get; set; }

    /// <summary>The card beside the list while the pointer is over an entry.</summary>
    public HeroHoverCard Card => _card;

    /// <param name="session">The game.</param>
    /// <param name="listed">Whose heroes are listed: the current player's by default; in a LAN game this screen's player's in another's turn.</param>
    public void Bind(GameSession session, Func<PlayerId>? listed = null)
    {
        _session = session;
        _listed = listed ?? (() => session.State.CurrentPlayer.Id);
        Refresh();
        // A list not shown (the hero screen's while it is closed, the map's behind a screen) waits until it shows (ADR-545).
        _refresh = new RefreshScheduler(this, Refresh).OnlyWhileShown().OnHeroDisplay(session.Events).OnLanguage();
    }

    /// <summary>
    /// Highlights the hero the app selected (by click on the map or here), and lists the heroes again at the end of the frame: whose heroes are
    /// listed can change with no game event (the viewer taken over when a replay is played on).
    /// </summary>
    public void ShowSelected(HeroId? hero)
    {
        _selected = hero;
        ShowPressed();
        _refresh?.Request();
    }

    /// <summary>
    /// The listed heroes in their order: an entry already shown is kept and given the hero's numbers; only a hero added or gone makes or
    /// frees one.
    /// </summary>
    private void Refresh()
    {
        var state = _session.State;
        var heroes = state.HeroesOf(_listed()).ToList();
        var listed = heroes.Select(h => h.Id).ToHashSet();

        // Taking out the hovered entry sends it mouse_exited at once: that is not the pointer leaving, so the card stays.
        _refreshing = true;
        foreach (var (goneId, gone) in _entries.Where(e => !listed.Contains(e.Key)).ToList())
        {
            _entries.Remove(goneId);
            RemoveChild(gone.Button);
            gone.Button.QueueFree();
        }

        _refreshing = false;
        var first = _card.GetIndex() + 1; // the card is a child too, before the entries
        for (var i = 0; i < heroes.Count; i++)
        {
            var hero = heroes[i];
            if (!_entries.TryGetValue(hero.Id, out var entry))
            {
                entry = Entry(hero);
                _entries[hero.Id] = entry;
                AddChild(entry.Button);
            }

            Show(entry, hero);
            if (entry.Button.GetIndex() != first + i)
            {
                MoveChild(entry.Button, first + i);
            }
        }

        if (_hovered is not { } id || !_entries.TryGetValue(id, out var hovered))
        {
            _hovered = null;
            _card.Leave();
            return;
        }

        // The card again beside the entry, with the hero's new numbers, once the column has placed it.
        var hoveredEntry = hovered.Button;
        Callable.From(() =>
        {
            if (_hovered == id && IsInstanceValid(hoveredEntry) && hoveredEntry.IsInsideTree())
            {
                ShowCard(id, hoveredEntry);
            }
        }).CallDeferred();
    }

    /// <summary>The card beside <paramref name="entry"/> with its hero's numbers now, not as the list was built; none for the selected hero.</summary>
    private void ShowCard(HeroId id, Control entry)
    {
        if (id != _selected && _session.State.MapHero(id) is { } hero)
        {
            _card.Show(HeroCard.Of(hero), entry.GetGlobalRect(), CardToLeft);
        }
        else
        {
            _card.Leave();
        }
    }

    /// <summary>Each entry pressed while its hero is the selected one.</summary>
    private void ShowPressed()
    {
        foreach (var (id, entry) in _entries)
        {
            entry.Button.SetPressedNoSignal(id == _selected);
        }
    }

    /// <summary>One hero's entry: a toggle button with the portrait and the two bars, its label the hero's name for the status bar.</summary>
    private ListEntry Entry(Hero hero)
    {
        var button = new Button
        {
            Text = hero.Name,
            ToggleMode = true,
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin, // its own width, never stretched by the column
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var portrait = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            AnchorBottom = 1,
            OffsetLeft = PortraitInset,
            OffsetTop = PortraitInset,
            OffsetRight = PortraitInset + PortraitSide,
            OffsetBottom = -PortraitInset,
        };
        button.AddChild(portrait);
        var bars = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        bars.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var movement = new GaugeBar { Colour = GaugeBar.Movement, CustomMinimumSize = new Vector2(BarWidth, 0) };
        bars.AddChild(movement);
        var mana = new GaugeBar { Colour = GaugeBar.Mana, CustomMinimumSize = new Vector2(BarWidth, 0) };
        bars.AddChild(mana);
        var entry = new ListEntry(button, UiFrames.Bevel(button, BevelKind.Slot), portrait, movement, mana);
        button.AddChild(bars);
        bars.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        bars.OffsetLeft = -((2 * BarWidth) + (2 * UiSpacing.Cell));
        bars.OffsetRight = -UiSpacing.Cell - 2;
        bars.OffsetTop = PortraitInset + UiSpacing.Cell;
        bars.OffsetBottom = -PortraitInset - UiSpacing.Cell;

        var id = hero.Id;
        button.Pressed += () =>
        {
            HeroSelected?.Invoke(id);
            ShowPressed(); // a click toggles the button: it shows the selected hero again
        };
        button.MouseEntered += () =>
        {
            _hovered = id;
            ShowCard(id, button);
        };
        button.MouseExited += () =>
        {
            if (_hovered == id && !_refreshing)
            {
                _hovered = null;
                _card.Leave();
            }
        };
        return entry;
    }

    /// <summary>An entry given its hero's portrait, name, colour, bars and whether it is the selected one.</summary>
    private void Show(ListEntry entry, Hero hero)
    {
        var card = HeroCard.Of(hero);
        var button = entry.Button;
        if (entry.Shown != (card.Portrait, hero.Name))
        {
            entry.Shown = (card.Portrait, hero.Name);
            (button.Text, button.TooltipText) = (hero.Name, "");
            button.WithoutText(); // the name is the label on the status bar
            entry.Portrait.Texture = HeroIcons.PortraitOrPlaceholder(card.Portrait, hero.Name, PortraitSide);
            button.CustomMinimumSize = UiSizes.Size(PortraitInset + PortraitSide + (2 * BarWidth) + (3 * UiSpacing.Cell), PortraitSide + 2 * PortraitInset);
        }

        button.SetPressedNoSignal(hero.Id == _selected);
        entry.Frame.SelectedTint = Palette.ForPlayer(_session.State, hero.Owner); // the selected hero's rim and glow in the player's colour (ADR-310)
        entry.Movement.Gauge = card.Movement;
        entry.Mana.Gauge = card.Mana;
    }

    /// <summary>A hero's entry and the parts a refresh changes; <see cref="Shown"/> is the portrait and name it shows.</summary>
    private sealed class ListEntry(Button button, BevelFrame frame, TextureRect portrait, GaugeBar movement, GaugeBar mana)
    {
        public Button Button { get; } = button;

        public BevelFrame Frame { get; } = frame;

        public TextureRect Portrait { get; } = portrait;

        public GaugeBar Movement { get; } = movement;

        public GaugeBar Mana { get; } = mana;

        public (Core.Domain.Common.HeroTypeId? Portrait, string Name)? Shown { get; set; }
    }
}
