using System.Collections.Generic;
using System.Globalization;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// The resource icons among the UI icons (<see cref="Shared.Art.IconLibrary"/>, ADR-421): one per <see cref="ResourceType"/>. The art is scaled once per size and
/// cached, like <see cref="UiIcons"/>; a missing file gives null, and callers fall back to the resource's name.
/// </summary>
public static class ResourceIcons
{
    /// <summary>The icon size next to an amount in a line of text.</summary>
    public const int TextSize = 24;

    private static readonly Dictionary<(string, int), Texture2D?> Cache = [];

    /// <summary>
    /// A label for an amount of <paramref name="resource"/>, shortened past 6 digits for gold and 4 for the others ("321.7m", "31.7k";
    /// <see cref="ResourceAmountText"/>, ADR-186); a shortened amount names the full one in its tooltip, after <paramref name="tooltip"/> if given.
    /// </summary>
    public static Label AmountLabel(ResourceType resource, int amount, string tooltip = "")
    {
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        ShowAmount(label, resource, amount, tooltip);
        return label;
    }

    /// <summary>Sets <paramref name="label"/> to <paramref name="amount"/> as <see cref="AmountLabel"/> shows it.</summary>
    public static void ShowAmount(Label label, ResourceType resource, int amount, string tooltip = "")
    {
        label.Text = ResourceAmountText.Short(resource, amount);
        var full = ResourceAmountText.IsShortened(resource, amount) ? ResourceAmountText.Full(amount) : null;
        label.TooltipText = full is null ? tooltip : tooltip.Length > 0 ? Texts.Labelled(tooltip, full) : full;
        if (label.TooltipText.Length > 0)
        {
            label.MouseFilter = Control.MouseFilterEnum.Pass;
        }
    }

    /// <summary>The icon of <paramref name="resource"/> at <paramref name="size"/> pixels, or null if its file is missing.</summary>
    public static Texture2D? Get(ResourceType resource, int size = TextSize) => Load(resource.ToString().ToLowerInvariant(), size);

    /// <summary>
    /// The icon of <paramref name="resource"/> as a control for rows and tables, with the resource's name as its tooltip; a label with the
    /// name when the icon is missing.
    /// </summary>
    public static Control Badge(ResourceType resource, int size = TextSize)
    {
        if (Get(resource, size) is not { } texture)
        {
            return new Label { Text = resource.Name() };
        }

        return new TextureRect
        {
            Texture = texture,
            TooltipText = resource.Name(),
            MouseFilter = Control.MouseFilterEnum.Pass,
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(size, size),
        };
    }

    /// <summary>
    /// A cost or an income as one row: each resource's icon followed by its amount ("120 gold" in text when the icon is missing), "free" when
    /// nothing is due, then <paramref name="suffix"/> (" each", " a day") if given.
    /// </summary>
    public static HBoxContainer CostRow(ResourceSet cost, string suffix = "", int size = TextSize)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var any = false;
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            if (cost[resource] == 0)
            {
                continue;
            }

            any = true;
            var amount = ResourceAmountText.Short(resource, cost[resource]);
            if (Get(resource, size) is { } texture)
            {
                row.AddChild(new TextureRect
                {
                    Texture = texture,
                    TooltipText = resource.Name(),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                    CustomMinimumSize = new Vector2(size, size),
                });
                row.AddChild(AmountLabel(resource, cost[resource]));
            }
            else
            {
                var label = AmountLabel(resource, cost[resource]);
                label.Text = $"{amount} {resource.NameInSentence()}";
                row.AddChild(label);
            }
        }

        if (!any || suffix.Length > 0)
        {
            // The row's separation already spaces the suffix from the last amount.
            row.AddChild(new Label { Text = any ? suffix.TrimStart() : Texts.Line("common.free") + suffix, MouseFilter = Control.MouseFilterEnum.Ignore });
        }

        return row;
    }

    /// <summary>
    /// The player's gold on hand, as opposed to a price: the gold pile followed by the amount ("gold 11500" in text when the icon is
    /// missing), with "Your gold" as its tooltip.
    /// </summary>
    public static HBoxContainer Balance(int gold, int size = TextSize)
    {
        var row = new HBoxContainer { TooltipText = Texts.Key("widget.resource-icons.your-gold") };
        row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var amount = ResourceAmountText.Short(ResourceType.Gold, gold);
        if (ResourceAmountText.IsShortened(ResourceType.Gold, gold))
        {
            row.TooltipText = Texts.Line("widget.resource-icons.gold-amount", ("gold", ResourceAmountText.Full(gold)));
        }

        if (Get(ResourceType.Gold, size) is { } texture)
        {
            row.AddChild(new TextureRect
            {
                Texture = texture,
                MouseFilter = Control.MouseFilterEnum.Pass,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = new Vector2(size, size),
            });
            row.AddChild(new Label { Text = amount, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass });
        }
        else
        {
            row.AddChild(new Label { Text = Texts.Line("widget.resource-icons.gold-text", ("amount", amount)), MouseFilter = Control.MouseFilterEnum.Pass });
        }

        return row;
    }

    /// <summary>A cost in words, for tooltips and other plain text: "2500 gold, 5 ore", or "free"; the amounts in full.</summary>
    public static string Describe(ResourceSet cost)
    {
        var parts = Enum.GetValues<ResourceType>().Where(t => cost[t] != 0)
            .Select(t => $"{cost[t].ToString(CultureInfo.InvariantCulture)} {t.NameInSentence()}").ToList();
        return parts.Count == 0 ? Texts.Line("info.free") : string.Join(", ", parts);
    }

    /// <summary>
    /// <paramref name="before"/>, the <see cref="CostRow"/> of <paramref name="cost"/> and <paramref name="after"/> on one line, for a sentence
    /// that names a price ("Each for Orrin: [gold] 55").
    /// </summary>
    public static HBoxContainer CostLine(string before, ResourceSet cost, string after = "")
    {
        var line = CostRow(cost, after);
        if (before.Length > 0)
        {
            var label = new Label { Text = before };
            line.AddChild(label);
            line.MoveChild(label, 0);
        }

        return line;
    }

    /// <summary>
    /// Moves the button's text into lines above a <see cref="CostRow"/> of <paramref name="cost"/>, centred inside the button, which grows to
    /// fit them. Call after setting <see cref="BaseButton.Disabled"/>: a disabled button's content is dimmed. Scripted input still names the
    /// button by its text with the cost in words on the last line (<see cref="AutoInput.LabelMeta"/>). With <paramref name="treasury"/> the cost is
    /// a <see cref="Widgets.CostLabel"/>: what the treasury lacks is marked, and the tooltip names it (ADR-294).
    /// </summary>
    public static T WithCost<T>(this T button, ResourceSet cost, string suffix = "", ResourceSet? treasury = null, bool inline = false, int? fontSize = null) where T : Button
    {
        // Joined with other text, a key (ADR-496) must be its line first: the engine translates only a text that is a key and nothing else.
        button.SetMeta(AutoInput.LabelMeta, (button.Text.Length > 0 ? button.Tr(button.Text) + "\n" : "") + Describe(cost) + suffix);
        var content = new BoxContainer { Vertical = !inline, MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        content.AddThemeConstantOverride("separation", inline ? UiSpacing.Gap : 0);
        if (button.Text.Length > 0)
        {
            content.AddChild(new Label { Text = button.Text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore });
        }

        var row = treasury is { } have ? new Widgets.CostLabel(cost, have, suffix) { MouseFilter = Control.MouseFilterEnum.Ignore } : CostRow(cost, suffix);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        if (row is Widgets.CostLabel { Lacking.IsEmpty: false } marked)
        {
            button.TooltipText = (button.TooltipText.Length > 0 ? button.Tr(button.TooltipText) + "\n" : "") + marked.TooltipText;
        }

        if (fontSize is { } size)
        {
            foreach (var label in content.GetChildren().Concat(row.GetChildren()).OfType<Label>())
            {
                label.AddThemeFontSizeOverride("font_size", size);
            }
        }

        content.AddChild(row);
        if (button.Disabled)
        {
            content.Modulate = UiTheme.DimmedDisabled;
        }

        button.Text = "";
        var frame = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "right" })
        {
            frame.AddThemeConstantOverride($"margin_{side}", UiSpacing.Gap);
        }

        foreach (var side in new[] { "top", "bottom" })
        {
            frame.AddThemeConstantOverride($"margin_{side}", UiSpacing.Cell);
        }

        frame.AddChild(content);
        button.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        void Fit() => button.CustomMinimumSize = button.CustomMinimumSize.Max(frame.GetCombinedMinimumSize());
        frame.MinimumSizeChanged += Fit;
        Fit();
        return button;
    }

    /// <summary>Shows <paramref name="resource"/>'s icon on the button, before its text.</summary>
    public static T WithResourceIcon<T>(this T button, ResourceType resource) where T : Button
    {
        if (Get(resource, UiIcons.ButtonSize) is { } texture)
        {
            button.Icon = texture;
        }

        return button;
    }

    private static Texture2D? Load(string file, int size)
    {
        if (Cache.TryGetValue((file, size), out var cached))
        {
            return cached;
        }

        var texture = UiIcons.LoadNamed(file, size);
        Cache[(file, size)] = texture;
        return texture;
    }
}
