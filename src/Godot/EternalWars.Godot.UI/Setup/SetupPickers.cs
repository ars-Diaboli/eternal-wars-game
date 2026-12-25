using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A small panel of choices under a picker's button, over the screen (ADR-225: the player colours, the town crests): a click outside or a choice
/// closes it. It stands in the picker's canvas layer, so the status bar names what the pointer is over in it.
/// </summary>
internal static class PickerOverlay
{
    public static void Open(Control anchor, Control content)
    {
        Node layer = anchor;
        while (layer.GetParent() is { } parent && layer is not CanvasLayer)
        {
            layer = parent;
        }

        var backdrop = new Control { Name = "PickerOverlay", MouseFilter = Control.MouseFilterEnum.Stop };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        backdrop.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true })
            {
                backdrop.QueueFree();
            }
        };

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Background, UiTheme.Border, UiSpacing.Gap));
        panel.AddChild(content);
        backdrop.AddChild(panel);
        layer.AddChild(backdrop);

        // Under the picker, kept on the screen.
        var below = anchor.GetGlobalRect();
        var screen = anchor.GetViewportRect().Size;
        var size = panel.GetCombinedMinimumSize();
        panel.Position = new Vector2(
            Mathf.Clamp(below.Position.X, 0, Math.Max(0, screen.X - size.X)),
            below.End.Y + size.Y <= screen.Y ? below.End.Y : Math.Max(0, below.Position.Y - size.Y));
    }

    /// <summary>Closes the panel holding <paramref name="choice"/>.</summary>
    public static void Close(Node choice)
    {
        for (var node = choice; node is not null; node = node.GetParent())
        {
            if (node.Name == "PickerOverlay")
            {
                node.QueueFree();
                return;
            }
        }
    }
}

/// <summary>
/// A player's colour on the new-game screen (ADR-225): a swatch that opens the eight colours; <see cref="Changed"/> says which was picked (the
/// screen swaps it with the player that had it).
/// </summary>
public partial class ColourPicker : Button
{
    private int _colour;

    public ColourPicker(int colour)
    {
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = UiSizes.Square(28);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Colour = colour;
        Pressed += () => PickerOverlay.Open(this, Choices());
    }

    /// <summary>A colour was picked (not the one shown).</summary>
    public event Action<int>? Changed;

    /// <summary>The colour shown, 0 … <see cref="Player.ColourCount"/> − 1.</summary>
    public int Colour
    {
        get => _colour;
        set
        {
            _colour = value;
            Paint(this, value);
            TooltipText = Texts.Line("setup.setup-pickers.colour", ("colour", Player.ColourName(value)));
            SetMeta(AutoInput.LabelMeta, $"Colour {Player.ColourNames[value]}");
        }
    }

    private Control Choices()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        for (var colour = 0; colour < Player.ColourCount; colour++)
        {
            var picked = colour;
            var swatch = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = UiSizes.Square(32), TooltipText = Player.ColourName(colour) };
            swatch.SetMeta(AutoInput.LabelMeta, Player.ColourNames[colour]);
            Paint(swatch, colour, selected: colour == _colour);
            swatch.Pressed += () =>
            {
                PickerOverlay.Close(swatch);
                if (picked != _colour)
                {
                    Changed?.Invoke(picked);
                }
            };
            row.AddChild(swatch);
        }

        return row;
    }

    private static void Paint(Button button, int colour, bool selected = false)
    {
        var fill = Palette.ForColour(colour);
        foreach (var (state, shade) in new[] { ("normal", fill), ("hover", fill.Lightened(0.2f)), ("pressed", fill.Darkened(0.2f)), ("focus", fill) })
        {
            button.AddThemeStyleboxOverride(state, UiTheme.Box(shade, selected ? Colors.White : UiTheme.Border, 0, borderWidth: selected ? 3 : 1));
        }
    }
}

/// <summary>
/// A player's town on the new-game screen (ADR-225): the chosen town's crest ("?" for Random), which opens the towns' crests, four a row, with
/// a "Random" button under it; <see cref="Towns"/> are those the map lets the player take (ADR-257). Hovering a crest puts the town's name on the
/// status bar.
/// </summary>
public partial class CrestPicker : Button
{
    /// <summary>The crest's size on the row.</summary>
    private const int RowCrest = 28;

    /// <summary>A crest's size in the panel.</summary>
    private const int PanelCrest = 48;

    private string? _town;

    public CrestPicker()
    {
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(RowCrest + (2 * UiIcons.IconPadding), RowCrest + (2 * UiIcons.IconPadding));
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        IconAlignment = HorizontalAlignment.Center;
        Town = null;
        Pressed += () => PickerOverlay.Open(this, Choices());
    }

    /// <summary>The town picked (another than the one shown).</summary>
    public event Action? Changed;

    /// <summary>The towns offered, in their order (the map's factions for the player, ADR-257); Random draws among them.</summary>
    public IReadOnlyList<string> Towns { get; init; } = [.. BuiltInMapObjects.PlayableTowns.Select(t => t.Value)];

    /// <summary>The chosen town type (<see cref="BuiltInMapObjects.PlayableTowns"/>); null is Random.</summary>
    public string? Town
    {
        get => _town;
        set
        {
            _town = value;
            var crest = value is null ? null : Heraldry.Crest(value, RowCrest);
            Icon = crest;
            Text = crest is not null ? "" : value is null ? "?" : NameOf(value);
            var name = LineOf(value).Text;
            TooltipText = Texts.Line("setup.setup-pickers.town", ("town", name));
            SetMeta(AutoInput.LabelMeta, name);
        }
    }

    /// <summary>A town chosen, by its name; "Random" for none.</summary>
    public static KeyedLine LineOf(string? town) => town is null ? KeyedLine.Of("common.random") : KeyedLine.Written(NameOf(town));

    /// <summary>The town's name (the faction), or its id when the catalog does not know it.</summary>
    public static string NameOf(string town) =>
        MapObjectCatalog.Default.TryGet(BuiltInMapObjects.TownId(town), out var definition) ? definition.Name : town;

    private Control Choices()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Gap);
        foreach (var town in Towns)
        {
            var name = NameOf(town);
            var crest = new Button { FocusMode = FocusModeEnum.None, TooltipText = name, ToggleMode = true, ButtonPressed = town == _town };
            if (Heraldry.Crest(town, PanelCrest) is { } texture)
            {
                crest.Icon = texture;
                crest.IconAlignment = HorizontalAlignment.Center;
                crest.CustomMinimumSize = new Vector2(PanelCrest + (2 * UiIcons.IconPadding), PanelCrest + (2 * UiIcons.IconPadding));
                crest.SetMeta(AutoInput.LabelMeta, name);
            }
            else
            {
                crest.Text = name;
            }

            crest.Pressed += () => Pick(crest, town);
            grid.AddChild(crest);
        }

        box.AddChild(grid);
        var random = new Button { Text = Texts.Key("common.random"), FocusMode = FocusModeEnum.None,
            TooltipText = Towns.Count == BuiltInMapObjects.PlayableTowns.Count ? Texts.Key("setup.setup-pickers.town-any")
                : Texts.Key("setup.setup-pickers.town-some") };
        random.Pressed += () => Pick(random, null);
        box.AddChild(random);
        return box;
    }

    private void Pick(Node choice, string? town)
    {
        PickerOverlay.Close(choice);
        if (town != _town)
        {
            Town = town;
            Changed?.Invoke();
        }
    }
}

/// <summary>
/// A player's hero on a random map's row (ADR-433): the chosen hero's portrait and name ("Random" when none), which opens the town's heroes'
/// portraits by class, the mages then the warriors, four a row, with a "Random" button under them. With no town picked there is nothing to
/// choose: the hero is drawn. Hovering a portrait puts the hero's name on the status bar. A hand-made map's starting hero shows the same way,
/// faded and not clickable (<see cref="Fixed"/>).
/// </summary>
public partial class HeroPicker : Button
{
    /// <summary>The portrait's size on the row.</summary>
    private const int RowPortrait = 28;

    /// <summary>A portrait's size in the panel.</summary>
    private const int PanelPortrait = 64;

    private IReadOnlyList<HeroDefinition> _heroes = [];
    private HeroDefinition? _hero;

    public HeroPicker()
    {
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = UiSizes.Size(150, RowPortrait + (2 * UiIcons.IconPadding));
        Alignment = HorizontalAlignment.Left;
        Pressed += () => PickerOverlay.Open(this, Choices());
        Heroes = [];
    }

    /// <summary>Another hero was picked.</summary>
    public event Action? Changed;

    /// <summary>
    /// A hero the player cannot change, as a row shows a picked one but faded and not clickable: a hand-made map's starting hero (its portrait,
    /// or its lettered placeholder, and name), or "Random" for a placeholder hero, drawn when the game starts.
    /// </summary>
    public static Button Fixed(Core.Domain.Game.MapPreviewHero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return new Button
        {
            Disabled = true,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = UiSizes.Size(150, RowPortrait + (2 * UiIcons.IconPadding)),
            Alignment = HorizontalAlignment.Left,
            Icon = hero.Placeholder ? null : HeroIcons.PortraitOrPlaceholder(hero.Portrait, hero.Name, RowPortrait),
            Text = hero.Placeholder ? Texts.Line("common.random") : hero.Name,
            Modulate = UiTheme.DimmedDisabled,
            TooltipText = hero.Placeholder
                ? Texts.Line("setup.setup-pickers.hero-fixed-random")
                : Texts.Line("setup.setup-pickers.hero-fixed", ("hero", hero.Name)),
        };
    }

    /// <summary>The heroes offered (the town's), in their order; setting them shows Random. None leaves only a random hero.</summary>
    public IReadOnlyList<HeroDefinition> Heroes
    {
        get => _heroes;
        set
        {
            _heroes = value;
            Disabled = value.Count == 0;
            Show(null);
        }
    }

    /// <summary>The chosen hero's id; null is Random. An id not offered shows Random.</summary>
    public string? HeroId
    {
        get => _hero?.Id.Value;
        set => Show(_heroes.FirstOrDefault(h => h.Id.Value == value));
    }

    /// <summary>The chosen hero: "Nymara (Magic)", or "random hero".</summary>
    public KeyedLine Description => _hero is { } hero
        ? KeyedLine.Of("setup.setup-pickers.hero-class", ("hero", hero.Name), ("class", hero.Class.Line()))
        : KeyedLine.Of("setup.setup-pickers.random-hero");

    private static string ClassName(HeroDefinition hero) => hero.Class.DisplayName();

    private void Show(HeroDefinition? hero)
    {
        _hero = hero;
        Icon = hero is null ? null : HeroIcons.PortraitOrPlaceholder(hero.Id, hero.Name, RowPortrait);
        Text = hero?.Name ?? Texts.Line("common.random");
        TooltipText = Disabled ? Texts.Line("setup.setup-pickers.hero-no-town")
            : hero is null ? Texts.Line("setup.setup-pickers.hero-none")
            : Texts.Line("setup.setup-pickers.hero", ("hero", Description));
    }

    private Control Choices()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        foreach (var heroClass in new[] { HeroClass.Mage, HeroClass.Warrior })
        {
            var title = heroClass.DisplayName();
            var heroes = _heroes.Where(h => h.Class == heroClass).ToList();
            if (heroes.Count == 0)
            {
                continue;
            }

            box.AddChild(new Label { Text = title });
            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
            grid.AddThemeConstantOverride("v_separation", UiSpacing.Gap);
            foreach (var hero in heroes)
            {
                var portrait = new Button
                {
                    FocusMode = FocusModeEnum.None,
                    ToggleMode = true,
                    ButtonPressed = hero == _hero,
                    Text = hero.Name,
                    Icon = HeroIcons.PortraitOrPlaceholder(hero.Id, hero.Name, PanelPortrait),
                    IconAlignment = HorizontalAlignment.Center,
                    VerticalIconAlignment = VerticalAlignment.Top,
                    CustomMinimumSize = new Vector2(PanelPortrait + (6 * UiIcons.IconPadding), 0),
                    TooltipText = $"{hero.Name}, {ClassName(hero)}",
                };
                portrait.Pressed += () => Pick(portrait, hero);
                grid.AddChild(portrait);
            }

            box.AddChild(grid);
        }

        var random = new Button { Text = Texts.Key("common.random"), FocusMode = FocusModeEnum.None, TooltipText = Texts.Key("setup.setup-pickers.hero-random") };
        random.Pressed += () => Pick(random, null);
        box.AddChild(random);
        return box;
    }

    private void Pick(Node choice, HeroDefinition? hero)
    {
        PickerOverlay.Close(choice);
        if (hero != _hero)
        {
            Show(hero);
            Changed?.Invoke();
        }
    }
}

/// <summary>
/// The game's difficulty on the new-game screen (ADR-225): five square buttons, the chess pieces from pawn to queen, one pressed at a time.
/// Hovering one puts its name and what it means (the starting resources, the score factor) on the status bar.
/// </summary>
public partial class DifficultyRow : HBoxContainer
{
    private readonly Dictionary<Difficulty, Button> _buttons = [];

    public DifficultyRow()
    {
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        var group = new ButtonGroup();
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            var button = new Button { ToggleMode = true, ButtonGroup = group, FocusMode = FocusModeEnum.None };
            if (DifficultyIcons.Get(level) is { } texture)
            {
                button.Icon = texture;
                button.IconAlignment = HorizontalAlignment.Center;
                var side = DifficultyIcons.Size + (2 * UiIcons.IconPadding);
                button.CustomMinimumSize = new Vector2(side, side);
            }
            else
            {
                button.Text = level.Name();
                button.CustomMinimumSize = UiSizes.Width(76);
            }

            button.SetMeta(AutoInput.LabelMeta, level.Name());
            button.Pressed += () => Changed?.Invoke();
            _buttons[level] = button;
            AddChild(button);
        }

        Show(Difficulty.Normal);
    }

    /// <summary>The player pressed another level.</summary>
    public event Action? Changed;

    /// <summary>The level pressed.</summary>
    public Difficulty Selected => _buttons.First(b => b.Value.ButtonPressed).Key;

    /// <summary>
    /// Presses <paramref name="level"/>: a hand-made map's own difficulty (Normal when it sets none), Normal on a random map (ADR-225). The level
    /// pressed sets every player's start, the map's own too: a map file has no starting resources of its own (ADR-227).
    /// </summary>
    public void Show(Difficulty level)
    {
        foreach (var (each, button) in _buttons)
        {
            button.SetPressedNoSignal(each == level);
            button.TooltipText = DifficultyText.Describe(each);
        }
    }
}
