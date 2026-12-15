using System.Globalization;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The town's shops (ADR-296): the mage guild's shelves (or the war lodge's warcries) with the visiting hero's spells and the spell book; the
/// tavern's hero cards, rumour and Thieves' Guild; the marketplace's two columns of resources with the rate, the amount and Trade, the Silo, and
/// sending to a teammate; the blacksmith's machine cards.
/// </summary>
internal sealed class ShopsWindowSection(TownScreenPanel panel)
{
    /// <summary>The spells the visiting hero learned in this town since the screen opened (the guild's "learned now" mark).</summary>
    internal HashSet<SpellId> LearnedHere { get; } = [];

    private readonly MarketplaceView _market = new();

    // The mage guild --------------------------------------------------------------------------------------

    /// <summary>The guild's events beside every window's: the visiting hero, the spells and warcries it learned here, its spell book.</summary>
    internal void GuildEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.OnHeroPresence(events, panel)
            .On<SpellsLearned>(events, e => panel.IsShown(e.Town))
            .On<WarcriesLearned>(events, e => panel.IsShown(e.Town))
            .On<SpellBookBought>(events, e => panel.IsShown(e.Town))
            .OnTreasury(events, panel);

    internal void FillGuild(Town town, VBoxContainer body)
    {
        var state = panel.State;
        var catalog = TownRules.Buildings(state, town);
        if (catalog.Contains(BuiltInBuildings.WarLodge) && !catalog.Contains(BuiltInBuildings.MageGuild))
        {
            FillWarLodge(town, body);
            return;
        }

        if (!catalog.Contains(BuiltInBuildings.MageGuild))
        {
            body.AddChild(TownScreenPanel.Note($"{town.Name} has no mage guild."));
            return;
        }

        var hero = TownRules.VisitingHero(state, town);
        var guild = town.Level(BuiltInBuildings.MageGuild);
        var top = new HBoxContainer();
        top.AddChild(new Label { Text = hero is null ? "No hero is visiting: spells are learned on a visit." : $"{hero.Name} visits.", ThemeTypeVariation = UiTheme.QuietLabel });
        if (hero is not null && guild > 0)
        {
            top.AddChild(SpellBookButton(town, hero));
        }

        body.AddChild(top);
        for (var level = 1; level <= catalog.MaxLevel(BuiltInBuildings.MageGuild); level++)
        {
            var shelf = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel };
            var row = new HBoxContainer();
            shelf.AddChild(row);
            row.AddChild(new Label { Text = $"Level {level}", CustomMinimumSize = UiSizes.Width(UiSizes.TownLevelLabelWidth), VerticalAlignment = VerticalAlignment.Center });
            if (level > guild)
            {
                row.AddChild(TownScreenPanel.Note(Texts.Line("guild.locked", ("building", catalog.Get(BuiltInBuildings.MageGuild, level).Name))));
            }
            else
            {
                foreach (var spell in town.GuildSpells.GetValueOrDefault(level) ?? [])
                {
                    row.AddChild(SpellSlot(spell, hero, null));
                }

                foreach (var school in MagicRules.SchoolBuildings(town))
                {
                    var spells = MagicRules.SchoolSpells(state, town, school);
                    if (spells.Count >= level)
                    {
                        row.AddChild(SpellSlot(spells[level - 1], hero, UiFrames.Accent(school)));
                    }
                }
            }

            body.AddChild(shelf);
        }
    }

    /// <summary>A spell on a shelf: its icon and name, a mark when the hero knows it, "learned now" when it was learned on this visit, greyed with the reason when the hero cannot learn it.</summary>
    private Control SpellSlot(SpellId id, Hero? hero, Color? school)
    {
        var state = panel.State;
        if (!state.Spells.TryGet(id, out var spell))
        {
            return new Label { Text = id.Value };
        }

        var slot = new PanelContainer { CustomMinimumSize = UiSizes.Width(150) };
        if (school is { } colour)
        {
            slot.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, tint: colour, flat: UiTheme.Box(UiTheme.ButtonFace, colour, 4, 2))); // the school's colour on the rim
        }

        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        slot.AddChild(box);
        if (SpellIcons.Get(id, 48) is { } icon)
        {
            box.AddChild(new TextureRect { Texture = icon, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = Control.MouseFilterEnum.Ignore });
        }

        var known = hero is not null && MagicRules.Known(hero, state.Spells).Any(k => k.Spell.Id == id);
        var mark = LearnedHere.Contains(id) ? "✦ learned now" : known ? "✓ known" : "";
        box.AddChild(new Label { Text = spell.Name, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore });
        if (mark.Length > 0)
        {
            var label = new Label { Text = mark, HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = UiTheme.QuietLabel, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_color", LearnedHere.Contains(id) ? UiTheme.TextCaution : UiTheme.TextComplete);
            box.AddChild(label);
        }
        else if (hero is not null && !MagicRules.CanLearn(hero, spell))
        {
            slot.Modulate = UiTheme.DimmedDisabled;
            slot.TooltipText = hero.HasSpellBook
                ? $"{hero.Name} needs more {BuiltInSkills.SchoolGroup(spell.School)} magic for a level {spell.Level} spell."
                : $"{hero.Name} has no spell book.";
        }

        slot.WithInfo(detailed => InfoSheets.Spell(panel.Session.State, id, 1, detailed, hero));
        return slot;
    }

    private Button SpellBookButton(Town town, Hero hero)
    {
        var refusal = MagicRules.CheckBuySpellBook(panel.State, town);
        var book = new Button { Text = hero.HasSpellBook ? "Spell book (owned)" : "Buy a spell book", Disabled = refusal is not null, TooltipText = refusal ?? "" };
        if (!hero.HasSpellBook)
        {
            book.WithCost(MagicRules.SpellBookCost, treasury: panel.Treasury);
        }
        else
        {
            book.WithIcon(UiIcon.SpellBook);
        }

        book.Pressed += () => panel.Run(new BuySpellBookCommand(panel.Player, town.Id));
        return book;
    }

    /// <summary>The war lodge (Stronghold, Bestiary, ADR-071): the warcries by level, the visiting hero's learned ones marked.</summary>
    private void FillWarLodge(Town town, VBoxContainer body)
    {
        var state = panel.State;
        var catalog = TownRules.Buildings(state, town);
        var lodge = town.Level(BuiltInBuildings.WarLodge);
        var hero = TownRules.VisitingHero(state, town);
        body.AddChild(TownScreenPanel.Note(hero is null ? "No hero is visiting: warcries are learned on a visit." : $"{hero.Name} has learned warcries up to level {hero.WarcriesLearned}."));
        foreach (var warcry in Enum.GetValues<Warcry>())
        {
            var level = PrimalFury.LevelOf(warcry);
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = $"Level {level}", CustomMinimumSize = UiSizes.Width(UiSizes.TownLevelLabelWidth) });
            row.AddChild(new Label { Text = warcry.ToString(), CustomMinimumSize = UiSizes.Width(160) });
            if (level > lodge)
            {
                row.Modulate = UiTheme.DimmedLocked;
                row.AddChild(TownScreenPanel.Note(level <= catalog.MaxLevel(BuiltInBuildings.WarLodge) ? $"Needs {catalog.Get(BuiltInBuildings.WarLodge, level).Name}." : "Not taught here."));
            }
            else if (hero is not null && hero.WarcriesLearned >= level)
            {
                row.AddChild(TownScreenPanel.Note("✓ learned", UiTheme.TextComplete));
            }

            body.AddChild(row);
        }
    }

    // The tavern ------------------------------------------------------------------------------------------

    /// <summary>
    /// The tavern's events beside every window's (the week's pool comes with the turn): a hero hired or dismissed anywhere (the offers), the
    /// town's entrance taken or freed, and what the owner can pay.
    /// </summary>
    internal void TavernEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<HeroHired>(events)
            .On<HeroDismissed>(events)
            .OnHeroPresence(events, panel)
            .OnTreasury(events, panel);

    /// <summary>The hero picked in the tavern window, kept while the window is built again (a hire, the treasury).</summary>
    private HeroTypeId? _tavernPick;

    internal void FillTavern(Town town, VBoxContainer body)
    {
        var state = panel.State;
        if (town.Level(BuiltInBuildings.Tavern) < 1)
        {
            body.AddChild(panel.NotBuilt(town, BuiltInBuildings.Tavern));
            return;
        }

        // The guild and the week's rumour on one line above the offers (ADR-481).
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", UiSpacing.Section);
        var closed = ThievesGuild.Closed(state);
        var guild = new Button
        {
            Text = "Thieves' guild",
            Disabled = closed is not null,
            TooltipText = closed ?? "How you rank against the other players; more taverns show more",
        }.WithIcon(UiIcon.ThievesGuild);
        guild.Pressed += () => panel.RequestGuild();
        top.AddChild(guild);
        if (TavernRules.Rumour(state, panel.Player) is { } rumour)
        {
            var note = TownScreenPanel.Note($"Rumour has it: {rumour}");
            note.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            top.AddChild(note);
        }

        body.AddChild(top);
        var offers = TavernRules.Offers(state, panel.Player, town);
        body.AddChild(offers.Count == 0
            ? new Label { Text = "Nobody is looking for work this week." }
            : TavernCard.Offers(panel.Session, town, offers, _tavernPick, hero => _tavernPick = hero, text => panel.Status.Text = text, OpenTavernBook));
    }

    /// <summary>
    /// A tavern hero's spell book (ADR-508), as the hero screen opens it, over this screen: the hero as hiring brings it, so its spells are only
    /// read; a cast says to hire it first. Closes with Escape, its seal or a click beside it.
    /// </summary>
    private void OpenTavernBook(Hero hero)
    {
        if (panel.TavernBook is not { } book)
        {
            book = panel.TavernBook = new Books.SpellBookView();
            panel.AddChild(book);
            book.CloseRequested += book.Close;
        }

        void Refuse(string _) => book.ShowMessage($"Hire {hero.Name} to cast its spells.");
        book.Show(Books.HeroSpellBook.Of(panel.Session.State, hero, new Books.HeroBookActions(Refuse, Refuse, () => Refuse(""), _ => Refuse(""))));
    }

    // The marketplace -------------------------------------------------------------------------------------

    /// <summary>
    /// The marketplace's events beside every window's: the owner's resources, and the marketplaces the player owns anywhere, which set the
    /// rates.
    /// </summary>
    internal void MarketplaceEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.OnTreasury(events, panel)
            .On<TownBuilt>(events)
            .On<TownBuildingDowngraded>(events)
            .On<ObjectOwnerChanged>(events, e => e.Kind == MapObjectKind.Town);

    internal void FillMarketplace(Town town, VBoxContainer body)
    {
        var state = panel.State;
        if (town.Level(BuiltInBuildings.Marketplace) < 1)
        {
            body.AddChild(panel.NotBuilt(town, BuiltInBuildings.Marketplace));
            return;
        }

        _market.Fill(body, state, null, command => panel.Run(command), () => panel.FillWindow(town));

        var level = town.Level(BuiltInBuildings.Marketplace);
        var income = TownRules.Buildings(state, town).Get(BuiltInBuildings.Marketplace, Math.Min(level, TownRules.Buildings(state, town).MaxLevel(BuiltInBuildings.Marketplace))).Income;
        if (income != ResourceSet.Empty)
        {
            var silo = new HBoxContainer();
            silo.AddChild(new Label { Text = panel.BuildingName(town, BuiltInBuildings.Marketplace), ThemeTypeVariation = UiTheme.QuietLabel });
            silo.AddChild(ResourceIcons.CostRow(income, " a day"));
            body.AddChild(silo);
        }

        FillSendToAlly(body);
    }

    /// <summary>Sending resources to a teammate (ADR-296): shown only when the player has one still in the game, never in a tournament (ADR-366).</summary>
    private void FillSendToAlly(VBoxContainer body)
    {
        var state = panel.State;
        var allies = state.Players.Where(p => !p.IsDefeated && state.AreAllies(panel.Player, p.Id)).ToList();
        if (allies.Count == 0 || state.Rules.Tournament) // a tournament has no trading (ADR-366)
        {
            return;
        }

        body.AddChild(new HSeparator());
        body.AddHeading(Texts.Key("market.recipient"));
        var to = new OptionButton();
        foreach (var ally in allies)
        {
            to.AddItem(ally.Name);
        }

        body.AddChild(to);
        var row = new HFlowContainer();
        var amounts = new Dictionary<ResourceType, SpinBox>();
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            row.AddChild(ResourceIcons.Badge(resource));
            var spin = new SpinBox { MinValue = 0, MaxValue = Math.Max(0, panel.Treasury[resource]), Step = 1, CustomMinimumSize = UiSizes.Width(90), TooltipText = resource.ToString() };
            amounts[resource] = spin;
            row.AddChild(spin);
        }

        var send = new Button { Text = Texts.Key("market.send") };
        send.Pressed += () =>
        {
            var amount = amounts.Aggregate(ResourceSet.Empty, (total, a) => total + ResourceSet.Of(a.Key, (int)a.Value.Value));
            panel.Run(new SendResourcesCommand(panel.Player, allies[Math.Max(0, to.Selected)].Id, amount));
        };
        row.AddChild(send);
        body.AddChild(row);
    }

    // The blacksmith --------------------------------------------------------------------------------------

    /// <summary>The blacksmith's events beside every window's: the visiting hero, the machines bought here, and what the owner can pay.</summary>
    internal void BlacksmithEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.OnHeroPresence(events, panel)
            .On<WarMachineBought>(events, e => panel.IsShown(e.Seller))
            .OnTreasury(events, panel);

    internal void FillBlacksmith(Town town, VBoxContainer body)
    {
        var state = panel.State;
        if (town.Level(BuiltInBuildings.Blacksmith) < 1)
        {
            body.AddChild(panel.NotBuilt(town, BuiltInBuildings.Blacksmith));
            return;
        }

        var hero = TownRules.VisitingHero(state, town);
        body.AddChild(TownScreenPanel.Note(hero is null ? "No hero is visiting: the machines are sold to a hero at the entrance." : $"Machines for {hero.Name}."));
        var cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        foreach (var slot in TownRules.BlacksmithStock(town.TownType))
        {
            var kind = WarMachines.KindOf(slot, town.TownType);
            var machine = WarMachines.Definition(kind);
            var card = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel, CustomMinimumSize = UiSizes.Width(240) };
            var box = new VBoxContainer();
            card.AddChild(box);
            if (HeroIcons.Machine(kind, 144, IconStyle.Coloured) is { } icon)
            {
                box.AddChild(new TextureRect { Texture = icon, StretchMode = TextureRect.StretchModeEnum.KeepCentered });
            }

            box.AddChild(new Label { Text = machine.Name, ThemeTypeVariation = UiTheme.HeadingLabel });
            box.AddChild(TownScreenPanel.Note($"Attack {machine.Attack}, Defense {machine.Defense}, damage {machine.MinDamage}–{machine.MaxDamage}, health {machine.Health}"));
            var owned = hero is not null && hero.WarMachines.Contains(slot) && WarMachines.KindOf(slot, ProgressionService.TownOf(state, hero)) == kind;
            if (owned)
            {
                box.AddChild(TownScreenPanel.Note($"{hero!.Name} has one.", UiTheme.TextComplete));
            }

            var refusal = TownRules.CheckBuyWarMachine(state, town, slot);
            var buy = new Button { Text = $"Buy {machine.Name}", Disabled = refusal is not null, TooltipText = refusal ?? "" }
                .WithCost(WarMachines.Cost(slot), treasury: panel.Treasury);
            buy.Pressed += () => panel.Run(new BuyWarMachineCommand(panel.Player, town.Id, slot));
            box.AddChild(buy);
            if (hero is not null && refusal is not null && !owned)
            {
                box.AddChild(TownScreenPanel.Note(refusal, UiTheme.TextRefusal));
            }

            card.WithInfo(detailed => InfoSheets.Creature(panel.Session.State, machine.Id, detailed));
            cards.AddChild(card);
        }

        body.AddChild(cards);
    }
}
