using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>One resource picker for town and adventure-map markets. Each host keeps its own selection.</summary>
internal sealed class MarketplaceView
{
    private ResourceType _give = ResourceType.Gold;
    private ResourceType _get = ResourceType.Ore;
    private int _amount = 1;

    public void Fill(VBoxContainer body, GameState state, MapObjectId? map, Action<GameCommand> run, Action refresh)
    {
        var have = state.CurrentPlayer.Resources;
        var playerColour = Palette.ForPlayer(state, state.CurrentPlayer.Id);
        var columns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap);
        columns.AddChild(ResourcePicker(Texts.Line("market.give"), true, have, playerColour, refresh));
        var middle = new VBoxContainer { CustomMinimumSize = UiSizes.Width(268), Alignment = BoxContainer.AlignmentMode.Center };
        columns.AddChild(middle);
        columns.AddChild(ResourcePicker(Texts.Line("market.get"), false, have, playerColour, refresh));
        body.AddChild(columns);

        var trade = Trade(state, map);
        var giveName = ResourceName(_give);
        var getName = ResourceName(_get);
        middle.AddChild(new Label { Text = $"{giveName}  →  {getName}", ThemeTypeVariation = UiTheme.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center });
        var rate = AmountLabel();
        rate.Text = trade.Rate;
        rate.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        middle.AddChild(rate);
        if (trade.Max > 0)
        {
            _amount = Math.Clamp(_amount, 1, trade.Max);
            var slider = new HSlider { MinValue = 1, MaxValue = trade.Max, Step = 1, Value = _amount, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var amounts = AmountLabel();
            var balances = AmountLabel();
            balances.AddThemeColorOverride("font_color", UiTheme.Accent);
            void Show()
            {
                var (paid, received) = trade.Totals(_amount);
                amounts.Text = $"{paid} {giveName}  →  {received} {getName}";
                balances.Text = $"{giveName}   {have[_give]} → {have[_give] - paid}\n{getName}   {have[_get]} → {have[_get] + received}";
            }
            slider.ValueChanged += v =>
            {
                _amount = (int)v;
                Show();
            };
            var row = new HBoxContainer();
            Button Step(string text, Action change)
            {
                var button = new Button { Text = text, CustomMinimumSize = UiSizes.Size(36, 36) };
                button.Pressed += change;
                return button;
            }

            row.AddChild(Step("−", () => slider.Value--));
            row.AddChild(slider);
            row.AddChild(Step("+", () => slider.Value++));
            middle.AddChild(row);
            var presets = new HBoxContainer();
            var half = Step(Texts.Key("market.half"), () => slider.Value = Math.Max(1, trade.Max / 2));
            var max = Step(Texts.Key("market.max"), () => slider.Value = trade.Max);
            half.SizeFlagsHorizontal = max.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            presets.AddChild(half);
            presets.AddChild(max);
            middle.AddChild(presets);
            middle.AddChild(amounts);
            middle.AddChild(balances);
            Show();
            var go = new Button { Text = Texts.Key("market.trade") };
            go.Pressed += () => run(trade.Command(_amount));
            middle.AddChild(go);
        }
        else
        {
            middle.AddChild(new Label { Text = trade.Refusal ?? "", AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = UiTheme.TextRefusal });
        }
    }

    private static Label AmountLabel()
    {
        var label = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", UiFonts.AmountSize);
        return label;
    }

    private static string ResourceName(ResourceType resource) => Texts.Line($"report.resource.{resource.ToString().ToLowerInvariant()}");

    /// <summary>
    /// Stock stays visible on each tile. The status bar names the side and resource, and gives the full amount only where the tile shortens it
    /// (ADR-697, ADR-757).
    /// </summary>
    private Control ResourcePicker(string title, bool give, ResourceSet have, Color playerColour, Action refresh)
    {
        var column = new VBoxContainer();
        column.AddChild(new Label { Text = title, ThemeTypeVariation = UiTheme.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center });
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        column.AddChild(grid);
        var group = new ButtonGroup();
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            var picked = give ? _give : _get;
            var opposite = resource == (give ? _get : _give);
            var name = ResourceName(resource);
            var stock = ResourceAmountText.Short(resource, have[resource]);
            var available = Texts.Line("market.stock", ("stock", ResourceAmountText.Full(have[resource])));
            var locked = !opposite ? null : Texts.Line(give ? "market.give-locked" : "market.receive-locked");
            var button = new Button
            {
                Text = $"{title} · {name}",
                CustomMinimumSize = UiSizes.Size(112, 132),
                Icon = ResourceIcons.Get(resource, 96),
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                TooltipText = locked ?? (ResourceAmountText.IsShortened(resource, have[resource]) ? available : ""),
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = resource == picked,
                Disabled = opposite,
            }.WithoutText();
            button.AccessibilityDescription = locked is null ? available : $"{available} · {locked}";
            button.AddThemeColorOverride(UiTheme.SelectionColor, playerColour);
            var amount = new Label
            {
                Text = button.Icon is null ? $"{name}\n{stock}" : stock,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = button.Icon is null ? VerticalAlignment.Center : VerticalAlignment.Bottom,
            };
            amount.AddThemeFontSizeOverride("font_size", UiFonts.AmountSize);
            button.AddChild(amount);
            amount.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            amount.OffsetBottom = -UiSpacing.Padding;
            var chosen = resource;
            button.Pressed += () =>
            {
                if (chosen == picked)
                {
                    return; // the selected resource and quantity stay put
                }

                if (give)
                {
                    _give = chosen;
                }
                else
                {
                    _get = chosen;
                }

                _amount = 1;
                refresh();
            };
            grid.AddChild(button);
        }

        return column;
    }

    /// <summary>The trade the two columns make: buying with gold, selling for gold, or one resource for another (ADR-296).</summary>
    private (string Rate, int Max, string? Refusal, Func<int, (long Paid, long Received)> Totals, Func<int, GameCommand> Command) Trade(GameState state, MapObjectId? map)
    {
        var player = state.CurrentPlayer.Id;
        MarketRate Rate(ResourceType resource) => map is null ? MarketplaceRules.TownRate(state, player, resource)!.Value : MarketplaceRules.MapRate(resource);
        var give = _give;
        var get = _get;
        var max = MarketplaceRules.TradeLimit(state.CurrentPlayer.Resources, give, get, Rate);
        if (get == ResourceType.Gold)
        {
            var sale = Rate(give);
            return (Texts.Line("market.sell", ("give", ResourceName(give)), ("price", sale.SellPrice)), max, Texts.Line("market.none", ("give", ResourceName(give))),
                n => (n, sale.GoldTotal(TradeDirection.Sell, n)),
                n => new TradeResourceCommand(player, give, TradeDirection.Sell, n, map));
        }

        var buy = Rate(get);
        var sell = give == ResourceType.Gold ? default : Rate(give);
        long Cost(int n) => give == ResourceType.Gold ? buy.GoldTotal(TradeDirection.Buy, n) : MarketplaceRules.ExchangeCost(sell, buy, n);
        return (Texts.Line("market.buy", ("get", ResourceName(get)), ("price", Cost(1)), ("give", ResourceName(give))), max,
            Texts.Line("market.short", ("give", ResourceName(give)), ("get", ResourceName(get))),
            n => (Cost(n), n),
            n => give == ResourceType.Gold ? new TradeResourceCommand(player, get, TradeDirection.Buy, n, map)
                : new ExchangeResourcesCommand(player, give, get, n, map));
    }
}
