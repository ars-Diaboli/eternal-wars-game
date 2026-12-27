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
    /// <summary>The Hall shows its price in the status bar, the standalone tile below its name.</summary>
    internal (ResourceSet Cost, ResourceSet Treasury)? HoverPrice { get; }

    /// <summary>A standalone tile's size.</summary>
    public static readonly Vector2 TileSize = new(168, 170);

    public BuildingTile(string name, Texture2D icon, int level, int maxLevel, BuildingStatus status, ResourceSet? cost, ResourceSet treasury, string tooltip,
        bool compact = false)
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
        // A Button measures its own caption, not its children.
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
        var levelText = maxLevel > 1 ? Texts.Line("widget.building-tile.level", ("level", Math.Min(level, maxLevel)), ("max", maxLevel)) : "";
        if (compact)
        {
            TooltipText = string.Join("\n", new[] { levelText, caption, tooltip }.Where(t => t.Length > 0).Distinct());
            AccessibilityDescription = TooltipText;
            if (maxLevel > 1)
            {
                var pips = new Control { MouseFilter = MouseFilterEnum.Ignore };
                picture.AddChild(pips);
                pips.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
                pips.OffsetLeft = -34;
                pips.OffsetRight = -2;
                pips.OffsetTop = 34;
                pips.OffsetBottom = 46;
                pips.Draw += () => DrawLevels(pips, level, maxLevel);
            }
        }
        else
        {
            if (maxLevel > 1)
            {
                box2.AddChild(new Label
                {
                    Text = levelText,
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
        }

        if (cost is { } price && status is not (BuildingStatus.Complete or BuildingStatus.Closed or BuildingStatus.Refused))
        {
            if (compact)
            {
                HoverPrice = (price, treasury);
                AccessibilityDescription = $"{ResourceIcons.Describe(price)}\n{TooltipText}";
                if (!treasury.CanAfford(price))
                {
                    mark.Visible = status != BuildingStatus.CannotAfford;
                    AddShortageMark(picture, right: !mark.Visible);
                }

                return;
            }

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

    private static void AddShortageMark(Control picture, bool right)
    {
        var badge = new Label
        {
            Text = "!", MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = UiSizes.Square(22),
        };
        badge.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        badge.AddThemeColorOverride("font_color", Colors.White);
        var style = UiTheme.Box(UiTheme.ShortageBadge, UiTheme.TextRefusal, 0);
        style.SetCornerRadiusAll(11);
        badge.AddThemeStyleboxOverride("normal", style);
        picture.AddChild(badge);
        badge.SetAnchorsAndOffsetsPreset(right ? LayoutPreset.TopRight : LayoutPreset.TopLeft);
        badge.Position += new Vector2(right ? -7 : 7, 3);
    }

    private static void DrawLevels(Control marks, int level, int maximum)
    {
        var step = Math.Min(11f, marks.Size.X / maximum);
        for (var i = 0; i < maximum; i++)
        {
            var center = marks.Size / 2 + Vector2.Right * ((i - (maximum - 1) / 2f) * step);
            var x = Vector2.Right * (step * 0.36f);
            var y = Vector2.Down * (step * 0.36f);
            Vector2[] diamond = [center - y, center + x, center + y, center - x];
            if (i < level)
            {
                marks.DrawColoredPolygon(diamond, UiTheme.BorderBright);
            }

            marks.DrawPolyline([.. diamond, diamond[0]], UiTheme.BorderBright, 1, true);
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
