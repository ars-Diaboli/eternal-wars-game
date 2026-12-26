using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A building as a tile (ADR-294): its picture, its name, "level n of m", the next level's cost (<see cref="CostLabel"/>, the lack marked) and its
/// state told twice, by the frame's colour and by a symbol, so it reads without colour: built out ✓, can build ⚒, can't afford ¤, needs
/// buildings ⛓, tomorrow ⌛ (the town has built today), closed for ever ✗ (a dwelling line the 7-of-9 rule shut; a building refused for another reason, the Grail
/// building without the Grail, shows ✗ with "can't build"). The picture shows the building type or the dwelling's creature (ADR-700).
/// Pressing a tile raises <see cref="BaseButton.Pressed"/>.
/// </summary>
public partial class BuildingTile : Button
{
    /// <summary>A tile's size in the Hall.</summary>
    public static readonly Vector2 TileSize = new(168, 170);

    public BuildingTile(string name, Texture2D icon, int level, int maxLevel, BuildingStatus status, ResourceSet? cost, ResourceSet treasury, string tooltip)
    {
        Status = status;
        CustomMinimumSize = TileSize;
        ClipContents = true;
        TooltipText = tooltip;
        AccessibilityName = name;
        SetMeta(AutoInput.LabelMeta, name);
        var (symbol, colour, caption) = Look(status);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
        {
            var lit = state is "hover" or "hover_pressed" or "focus";
            var box = UiTheme.Box(UiTheme.ButtonFace.Darkened(state == "pressed" ? 0.3f : 0.15f), lit ? colour.Lightened(0.3f) : colour, 4, lit ? 3 : 2);
            box.DrawCenter = state != "focus";
            // The shader's button with the state's colour on its rim (ADR-310); the focus stays a coloured line over it.
            AddThemeStyleboxOverride(state, state == "focus" ? box : UiFrames.Themed(BevelKind.Button, 4, tint: colour, flat: box));
        }

        var content = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        var box2 = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box2.AddThemeConstantOverride("separation", 2);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            content.AddThemeConstantOverride($"margin_{side}", 6);
        }

        content.AddChild(box2);
        AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // A Button measures its own caption, not its children. Include the whole price in the Hall's scrollable
        // width, even when the chosen font has wider figures.
        void Fit() => CustomMinimumSize = CustomMinimumSize.Max(content.GetCombinedMinimumSize());
        Ready += Fit;
        content.MinimumSizeChanged += Fit;

        // The picture with the state's symbol in its corner.
        var picture = new TextureRect
        {
            Texture = icon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = UiSizes.Height(48),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var mark = new Label { Text = symbol, TooltipText = caption, MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right };
        mark.AddThemeColorOverride("font_color", colour.Lightened(0.2f));
        mark.AddThemeColorOverride("font_outline_color", Colors.Black);
        mark.AddThemeConstantOverride("outline_size", 5);
        mark.AddThemeFontSizeOverride("font_size", UiFonts.TileMarkSize);
        picture.AddChild(mark);
        mark.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        mark.OffsetLeft = -32;
        mark.OffsetRight = -4;
        box2.AddChild(picture);

        box2.AddChild(new Label { Text = name, ClipText = true, MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center });
        if (maxLevel > 1)
        {
            box2.AddChild(new Label
            {
                Text = Texts.Line("widget.building-tile.level", ("level", Math.Min(level, maxLevel)), ("max", maxLevel)),
                ThemeTypeVariation = UiTheme.QuietLabel,
                MouseFilter = MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center,
            });
        }

        box2.AddChild(new Label
        {
            Text = caption,
            ThemeTypeVariation = UiTheme.QuietLabel,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            ClipText = true,
        });
        if (cost is { } price && status is not (BuildingStatus.Complete or BuildingStatus.Closed or BuildingStatus.Refused))
        {
            foreach (var part in PriceRows(price))
            {
                var row = new CostLabel(part, treasury, size: UiIcons.ButtonSize)
                {
                    MouseFilter = MouseFilterEnum.Ignore,
                    Alignment = BoxContainer.AlignmentMode.Center,
                };
                row.AddThemeConstantOverride("separation", 2);
                box2.AddChild(row);
            }
        }
    }

    /// <summary>
    /// A price of more than three resources stands in two rows, the magic resources under the rest: a high-tier dwelling asks for all six
    /// (ADR-764), and one row of them would push the last tier out of a small window.
    /// </summary>
    private static IEnumerable<ResourceSet> PriceRows(ResourceSet price)
    {
        var magic = new ResourceSet(Crystal: price.Crystal, Mercury: price.Mercury, Sulfur: price.Sulfur);
        return magic.IsEmpty || Enum.GetValues<ResourceType>().Count(r => price[r] > 0) <= 3 ? [price] : [price - magic, magic];
    }

    /// <summary>The state the tile shows.</summary>
    public BuildingStatus Status { get; }

    /// <summary>The symbol, the frame's colour and the words of a state.</summary>
    public static (string Symbol, Color Colour, string Caption) Look(BuildingStatus status) => status switch
    {
        BuildingStatus.Complete => ("✓", new Color(0.35f, 0.7f, 0.35f), Texts.Line("widget.building-tile.built")),
        BuildingStatus.Available => ("⚒", UiTheme.BorderBright, Texts.Line("widget.building-tile.can-build")),
        BuildingStatus.CannotAfford => ("¤", new Color(0.85f, 0.45f, 0.3f), Texts.Line("widget.building-tile.cant-afford")),
        BuildingStatus.NeedsBuildings => ("⛓", new Color(0.45f, 0.45f, 0.5f), Texts.Line("widget.building-tile.needs-buildings")),
        BuildingStatus.BuiltToday => ("⌛", new Color(0.4f, 0.6f, 0.85f), Texts.Line("widget.building-tile.tomorrow")),
        BuildingStatus.Closed => ("✗", new Color(0.55f, 0.2f, 0.2f), Texts.Line("widget.building-tile.closed-good")),
        _ => ("✗", new Color(0.55f, 0.2f, 0.2f), Texts.Line("widget.building-tile.cant-build")),
    };
}
