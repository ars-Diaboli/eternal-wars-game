using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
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
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap * 3);
        columns.AddChild(ResourceColumn(Texts.Line("market.give"), true, have, refresh));
        var middle = new VBoxContainer { CustomMinimumSize = UiSizes.Width(360) };
        columns.AddChild(middle);
        columns.AddChild(ResourceColumn(Texts.Line("market.get"), false, have, refresh));
        body.AddChild(columns);

        var trade = Trade(state, map);
        middle.AddChild(new Label { Text = trade.Rate, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center });
        if (trade.Max > 0)
        {
            _amount = Math.Clamp(_amount, 1, trade.Max);
            var slider = new HSlider { MinValue = 1, MaxValue = trade.Max, Step = 1, Value = _amount, CustomMinimumSize = UiSizes.Width(240) };
            var amounts = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            void Show() => amounts.Text = trade.Describe(_amount);
            slider.ValueChanged += v =>
            {
                _amount = (int)v;
                Show();
            };
            var max = new Button { Text = Texts.Key("market.max") };
            max.Pressed += () => slider.Value = trade.Max;
            var row = new HBoxContainer();
            row.AddChild(slider);
            row.AddChild(max);
            middle.AddChild(row);
            middle.AddChild(amounts);
            Show();
            var go = new Button { Text = Texts.Key("market.trade") };
            go.Pressed += () => run(trade.Command(_amount));
            middle.AddChild(go);
        }
        else
        {
            middle.AddChild(new Label { Text = trade.Refusal ?? "", Modulate = UiTheme.TextRefusal });
        }
    }

    /// <summary>A column of the six resources; the picked one is pressed. Gold may be given or got, never both sides at once.</summary>
    private Control ResourceColumn(string title, bool give, ResourceSet have, Action refresh)
    {
        var column = new VBoxContainer();
        column.AddHeading(title);
        var group = new ButtonGroup();
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            var picked = give ? _give : _get;
            var button = new Button
            {
                Text = $"{resource} ({ResourceAmountText.Short(resource, have[resource])})",
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = resource == picked,
                Alignment = HorizontalAlignment.Left,
                Disabled = resource == (give ? _get : _give),
            }.WithResourceIcon(resource);
            var chosen = resource;
            button.Pressed += () =>
            {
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
            column.AddChild(button);
        }

        return column;
    }

    /// <summary>The trade the two columns make: buying with gold, selling for gold, or one resource for another (ADR-296).</summary>
    private (string Rate, int Max, string? Refusal, Func<int, string> Describe, Func<int, GameCommand> Command) Trade(GameState state, MapObjectId? map)
    {
        var player = state.CurrentPlayer.Id;
        MarketRate Rate(ResourceType resource) => map is null ? MarketplaceRules.TownRate(state, player, resource)!.Value : MarketplaceRules.MapRate(resource);
        var give = _give;
        var get = _get;
        var max = MarketplaceRules.TradeLimit(state.CurrentPlayer.Resources, give, get, Rate);
        if (get == ResourceType.Gold)
        {
            var sale = Rate(give);
            return (Texts.Line("market.sell", ("give", give), ("price", sale.SellPrice)), max, Texts.Line("market.none", ("give", give)),
                n => Texts.Line("market.amount", ("count", n), ("resource", give), ("cost", sale.GoldTotal(TradeDirection.Sell, n)), ("payment", get)),
                n => new TradeResourceCommand(player, give, TradeDirection.Sell, n, map));
        }

        var buy = Rate(get);
        var sell = give == ResourceType.Gold ? default : Rate(give);
        long Cost(int n) => give == ResourceType.Gold ? buy.GoldTotal(TradeDirection.Buy, n) : MarketplaceRules.ExchangeCost(sell, buy, n);
        return (Texts.Line("market.buy", ("get", get), ("price", Cost(1)), ("give", give)), max,
            Texts.Line("market.short", ("give", give), ("get", get)),
            n => Texts.Line("market.amount", ("count", n), ("resource", get), ("cost", Cost(n)), ("payment", give)),
            n => give == ResourceType.Gold ? new TradeResourceCommand(player, get, TradeDirection.Buy, n, map)
                : new ExchangeResourcesCommand(player, give, get, n, map));
    }
}
