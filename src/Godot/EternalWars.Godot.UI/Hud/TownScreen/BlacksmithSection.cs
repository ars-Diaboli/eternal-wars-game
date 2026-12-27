using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.UI.Widgets;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// What the town sells the visiting hero: the blacksmith's war machines it lacks (ADR-056) and the mage guild's spell book (ADR-071, ADR-110);
/// then what the guild teaches now.
/// </summary>
internal sealed class BlacksmithSection(ITownSectionHost panel) : TownSection(panel)
{
    public HBoxContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public override void Show(Town town)
    {
        var state = State;
        Row.ClearChildren();
        var hero = TownRules.VisitingHero(state, town);
        if (town.Level(BuiltInBuildings.Blacksmith) > 0)
        {
            Row.AddChild(Machines(Panel, town));
        }

        if (hero is not null)
        {
            if (town.Level(BuiltInBuildings.MageGuild) > 0)
            {
                var refusal = MagicRules.CheckBuySpellBook(state, town)?.Text;
                var book = new Button
                {
                    Text = hero.HasSpellBook ? Texts.Key("town.blacksmith.book-owned") : Texts.Key("town.blacksmith.buy-book"),
                    Disabled = refusal is not null,
                    TooltipText = refusal ?? "",
                };
                if (!hero.HasSpellBook)
                {
                    book.WithCost(MagicRules.SpellBookCost, treasury: State.CurrentPlayer.Resources, fontSize: UiFonts.AmountSize);
                }
                else
                {
                    book.WithIcon(UiIcon.SpellBook); // a priced button lays its own lines out; the icon goes on the owned one only
                }

                book.Pressed += () => Run(new BuySpellBookCommand(state.CurrentPlayer.Id, town.Id));
                Row.AddChild(book);
            }
        }

        // What the guild teaches now (ADR-110).
        var offered = MagicRules.Offered(state, town).Select(s => state.Spells.TryGet(s, out var spell) ? Texts.Shown(spell.Name) : s).ToList();
        if (offered.Count > 0)
        {
            Row.AddChild(new Label { Text = Texts.Line("town.blacksmith.guild-spells", ("spells", string.Join(", ", offered))) });
        }
    }

    /// <summary>Both town screens keep the price and ownership in fixed rows, independent of the Buy button.</summary>
    internal static Control Machines(ITownSectionHost host, Town town)
    {
        var state = host.Session.State;
        var hero = TownRules.VisitingHero(state, town);
        var box = new VBoxContainer();
        box.AddChild(new Label
        {
            Text = hero is null ? Texts.Key("smith.absent") : Texts.Line("smith.visitor", ("hero", hero.Name)),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        var cards = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        cards.AddThemeConstantOverride("separation", UiSpacing.Section);
        box.AddChild(cards);
        foreach (var slot in TownRules.BlacksmithStock(town.TownType))
        {
            cards.AddChild(MachineCard(host, town, hero, slot));
        }

        return box;
    }

    private static Control MachineCard(ITownSectionHost host, Town town, Hero? hero, WarMachineSlot slot)
    {
        var state = host.Session.State;
        var player = state.CurrentPlayer;
        var kind = WarMachines.KindOf(slot, town.TownType);
        var machine = WarMachines.Definition(kind);
        var owned = hero is not null && TownRules.OwnsMachine(state, hero, slot, kind);
        var refusal = TownRules.CheckBuyWarMachine(state, town, slot)?.Text;
        var card = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel, CustomMinimumSize = UiSizes.Width(282) };
        var body = new VBoxContainer();
        card.AddChild(body);
        body.AddChild(new Label { Text = machine.Name, ThemeTypeVariation = UiTheme.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center });
        body.AddChild(new TextureRect
        {
            Texture = HeroIcons.Machine(kind, 112, IconStyle.Coloured), StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = UiSizes.Height(112), MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        body.AddChild(new Label
        {
            Text = Texts.Line("smith.stats", ("attack", machine.Attack), ("defense", machine.Defense)),
            HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = UiTheme.QuietLabel,
        });
        body.AddChild(new Label
        {
            Text = Texts.Line("smith.health", ("min", machine.MinDamage), ("max", machine.MaxDamage), ("health", machine.Health)),
            HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = UiTheme.QuietLabel,
        });
        body.AddChild(new HSeparator());
        var status = new Label
        {
            Text = hero is null ? Texts.Key("smith.no.hero") : owned ? Texts.Line("smith.owned", ("hero", hero.Name)) : Texts.Key("smith.missing"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        if (owned)
        {
            status.AddThemeColorOverride("font_color", UiTheme.TextComplete);
        }

        body.AddChild(status);
        var price = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        price.AddChild(new Label { Text = Texts.Key("smith.price"), ThemeTypeVariation = UiTheme.QuietLabel });
        price.AddChild(new CostLabel(WarMachines.Cost(slot), hero is null || owned ? null : player.Resources, fontSize: UiFonts.AmountSize));
        body.AddChild(price);
        if (hero is not null && !owned && refusal is not null)
        {
            body.AddChild(TownScreenPanel.Note(refusal, UiTheme.TextRefusal));
        }

        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var buy = new Button { Text = Texts.Line("smith.buy", ("name", machine.Name)), Disabled = refusal is not null, TooltipText = refusal ?? "" };
        buy.Pressed += () => host.Run(new BuyWarMachineCommand(player.Id, town.Id, slot));
        body.AddChild(buy);
        card.WithInfo(detailed => InfoSheets.Creature(state, machine.Id, detailed));
        return card;
    }

    /// <summary>The visiting hero, what it bought, and what the player can pay for.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnHeroPresence(refresh, events)
            .On<WarMachineBought>(events)
            .On<SpellBookBought>(events)
            .On<ResourcesChanged>(events);
}
