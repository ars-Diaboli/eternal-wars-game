using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>Owned dwellings and providers in reach, troop transfers from the picked stack and caravans in transit.</summary>
internal sealed class CaravanSection(ITownSectionHost panel) : TownSection(panel)
{
    public VBoxContainer Rows { get; } = new();

    protected override Node Anchor => Rows;

    public override void Show(Town town)
    {
        Rows.ClearChildren(detach: true);
        if (town.Level(BuiltInBuildings.Caravan) < 1)
        {
            return;
        }

        var queue = CaravanRules.Queue(State, town);
        Rows.AddChild(new Label
        {
            Text = Texts.Line("caravan.summary", ("town", town.Name), ("count", queue.Count), ("limit", CaravanRules.Limit(State, town)),
                ("reach", CaravanRules.MaxReach), ("speed", CaravanRules.DailyMovement)),
        });
        Transfers(town);
        foreach (var dwelling in CaravanRules.Dwellings(State, town, RouteView.Owner))
        {
            Hire(town, dwelling);
        }

        foreach (var provider in CaravanRules.Providers(State, town, RouteView.Owner))
        {
            Fetch(town, provider);
        }

        if (queue.Count > 0)
        {
            Rows.AddHeading(Texts.Key("caravan.queue"));
        }

        foreach (var caravan in queue)
        {
            Rows.AddChild(TownScreenPanel.Note(Texts.Line("caravan.incoming", ("goods", Goods(State, caravan)),
                ("place", PlaceName(State, State.GetObject(caravan.Source))), ("arrival", Remaining(caravan)))));
        }

        var outgoing = State.Caravans.Where(c => c.Owner == Player && c.Source == town.Id).ToList();
        if (outgoing.Count > 0)
        {
            Rows.AddHeading(Texts.Key("caravan.outgoing"));
        }

        foreach (var caravan in outgoing)
        {
            Rows.AddChild(TownScreenPanel.Note(Texts.Line("caravan.sent", ("goods", Goods(State, caravan)),
                ("place", State.GetObject(caravan.Destination).Name), ("arrival", Remaining(caravan)))));
        }
    }

    private void Hire(Town town, CreatureDwelling dwelling)
    {
        var offer = RecruitmentOffer.ByCaravan(State, dwelling, town);
        var creature = offer.Creature;
        var (route, refusal) = CaravanRules.PreviewOrder(State, town, dwelling);
        if (offer.Available == 0)
        {
            refusal = KeyedLine.Of("recruit.empty");
        }
        var title = Texts.Line("caravan.hire", ("name", creature.Name));
        var destination = RecruitControls.Garrison(town);
        var face = RecruitControls.Slot(creature, offer.Available, 64);
        var hire = AddRow(PlaceName(State, dwelling), RecruitControls.Stock(offer), destination, route, title, offer.Each, refusal?.Text, face);
        var player = Player;
        void Choose()
        {
            var request = RecruitControls.Quantity(State, offer, title, Texts.Key("caravan.dispatch"), destination, RecruitControls.Arrival(State, route));
            SliderDialog.Open(Rows, request, count => Run(new OrderCaravanCommand(player, town.Id, dwelling.Id, count)));
        }

        hire.Pressed += Choose;
        face.Pressed += Choose;
    }

    private void Fetch(Town town, ResourceProvider provider)
    {
        var (route, refusal) = CaravanRules.PreviewFetch(State, town, provider);
        var source = PlaceName(State, provider);
        var destination = Texts.Line("caravan.treasury", ("town", town.Name));
        var goods = Texts.Line("caravan.stored", ("goods", ResourceProviderRules.Describe(provider.Stored)));
        var growth = Texts.Line("caravan.production", ("goods", ResourceProviderRules.DescribeWeek(provider.Definition, State.Date.NextMonday)));
        var fetch = AddRow(source, goods + "\n" + growth, destination, route, Texts.Key("caravan.fetch"),
            CaravanRules.ResourceCaravanCost, refusal?.Text);
        var player = Player;
        fetch.Pressed += () =>
        {
            var details = new VBoxContainer();
            details.AddChild(new Label { Text = source, ThemeTypeVariation = UiTheme.HeadingLabel });
            details.AddChild(new Label { Text = goods });
            details.AddChild(new Label { Text = growth, ThemeTypeVariation = UiTheme.QuietLabel });
            details.AddChild(new Label { Text = Texts.Line("recruit.into", ("destination", destination)) });
            details.AddChild(new Label { Text = RecruitControls.Arrival(State, route) });
            details.AddChild(ResourceIcons.CostLine(Texts.Line("recruit.total"), CaravanRules.ResourceCaravanCost));
            ConfirmDialog.Open(Rows, Texts.Key("caravan.fetch"), details, Texts.Key("caravan.dispatch"),
                () => Run(new FetchResourcesCommand(player, town.Id, provider.Id)));
        };
    }

    private void Transfers(Town town)
    {
        var player = Player;
        var targets = State.ObjectsOf<Town>().Where(t => t.Owner == player && t != town).OrderBy(t => t.Id.Value).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        if (Panel.Armies.Picked is not { Army: TownArmy.Garrison } picked || town.Garrison[picked.Slot] is not { } stack)
        {
            Rows.AddChild(TownScreenPanel.Note(Texts.Key("caravan.pick")));
            return;
        }

        var creature = State.Creatures.Get(stack.Creature);
        foreach (var other in targets)
        {
            var (route, refusal) = CaravanRules.PreviewSend(State, town, picked.Slot, other);
            var title = Texts.Line("caravan.send", ("name", creature.Name));
            var destination = RecruitControls.Garrison(other);
            var face = RecruitControls.Slot(creature, stack.Count, 64);
            var send = AddRow(RecruitControls.Garrison(town), Texts.Line("recruit.stack", ("number", stack.Count), ("name", creature.Name)),
                destination, route, title, ResourceSet.Empty, refusal?.Text, face);
            void Choose()
            {
                var request = RecruitControls.Quantity(State, creature, stack.Count, ResourceSet.Empty, title, Texts.Key("caravan.dispatch"),
                    destination, RecruitControls.Arrival(State, route));
                SliderDialog.Open(Rows, request, count =>
                {
                    Run(new SendTroopsCommand(player, town.Id, picked.Slot, other.Id, count));
                    Panel.Armies.Picked = null;
                });
            }

            send.Pressed += Choose;
            face.Pressed += Choose;
        }
    }

    private Button AddRow(string source, string stock, string destination, CaravanRoute? route, string action, ResourceSet cost,
        string? refusal, Button? face = null)
    {
        var card = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel };
        Rows.AddChild(card);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        card.AddChild(row);
        if (face is not null)
        {
            face.CustomMinimumSize = UiSizes.Square(64);
            face.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            face.Disabled = refusal is not null;
            face.TooltipText = refusal ?? action;
            row.AddChild(face);
        }

        var details = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        details.AddChild(new Label { Text = source, ThemeTypeVariation = UiTheme.HeadingLabel });
        details.AddChild(TownScreenPanel.Note(stock));
        if (refusal is not null)
        {
            details.AddChild(TownScreenPanel.Note(refusal, UiTheme.TextRefusal));
        }

        row.AddChild(details);
        var delivery = new VBoxContainer { CustomMinimumSize = UiSizes.Width(250), Alignment = BoxContainer.AlignmentMode.Center };
        delivery.AddChild(new Label { Text = destination, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        delivery.AddChild(TownScreenPanel.Note(RecruitControls.Arrival(State, route)));
        row.AddChild(delivery);
        var price = new VBoxContainer { CustomMinimumSize = UiSizes.Width(114), Alignment = BoxContainer.AlignmentMode.Center };
        price.AddChild(new Label { Text = face is not null && !cost.IsEmpty ? Texts.Key("recruit.each") : Texts.Key("recruit.total"), ThemeTypeVariation = UiTheme.QuietLabel });
        price.AddChild(new CostLabel(cost, State.CurrentPlayer.Resources));
        row.AddChild(price);
        var button = new Button
        {
            Text = action, Disabled = refusal is not null, TooltipText = refusal ?? "",
            CustomMinimumSize = UiSizes.Width(150), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        row.AddChild(button);
        return button;
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => WatchCaravans(refresh, events);

    internal void WatchCaravans(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<CaravanDispatched>(events)
            .On<CaravanArrived>(events)
            .On<CaravanReturned>(events)
            .On<CaravanLost>(events)
            .On<DwellingRecruited>(events)
            .On<DwellingCreaturesGrew>(events)
            .On<ObjectOwnerChanged>(events, e => Panel.Shown?.Owner is { } owner && (e.Previous == owner || e.Current == owner)
                && State.FindObject(e.Object) is CreatureDwelling or ResourceProvider or Town)
            .On<ProviderStockChanged>(events)
            .OnTreasury(events, Panel)
            .On<GarrisonChanged>(events, e => State.FindObject(e.Town) is Town { Owner: { } owner } && Panel.IsOwner(owner));

    private string Remaining(Caravan caravan) => caravan.DaysLeft == 0 ? Texts.Line("caravan.waiting")
        : Texts.Line("caravan.arrival", ("day", State.Date.AbsoluteDay + caravan.DaysLeft));

    private static string Goods(GameState state, Caravan caravan) =>
        caravan.Cargo is { } cargo ? ResourceProviderRules.Describe(cargo)
            : Texts.Line("recruit.stack", ("number", caravan.Count), ("name", state.Creatures.Get(caravan.Creature).Name));

    private static string PlaceName(GameState state, MapObject place) => place is Town town ? town.Name
        : Texts.Line("caravan.source", ("name", place is CreatureDwelling dwelling
            ? Texts.Line("dwelling.title", ("name", state.Creatures.Get(dwelling.Creature).Name)) : place.Definition.Name),
            ("x", place.Position.X), ("y", place.Position.Y));
}
