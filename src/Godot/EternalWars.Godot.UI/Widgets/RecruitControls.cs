using System.Globalization;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud.TownScreen;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>The recruitment window's stack face and quantity picker, shared by dwellings and caravans.</summary>
internal static class RecruitControls
{
    internal static Button Slot(CreatureDefinition creature, int? count, int size, int? countSize = null)
    {
        var slot = new Button
        {
            ThemeTypeVariation = UiTheme.SlotButton, ClipText = true,
            Icon = CreatureIcons.Get(creature.Id.Value, size), IconAlignment = HorizontalAlignment.Center, ExpandIcon = true,
        };
        if (count is { } number)
        {
            var label = new Label { Text = number.ToString(CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Right };
            if (UiFonts.BodyBold is { } bold)
            {
                label.AddThemeFontOverride("font", bold);
            }

            if (countSize is { } fontSize)
            {
                label.AddThemeFontSizeOverride("font_size", fontSize);
            }

            SlotOverlay.Outline(label);
            slot.AddChild(SlotOverlay.Place(label, Control.LayoutPreset.BottomRight));
        }

        return slot;
    }

    /// <summary>A read-only portrait with the quantity also written beside the name at small sizes.</summary>
    internal static Control Stack(CreatureDefinition creature, int count, int size = 40)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(new TextureRect
        {
            Texture = CreatureIcons.Get(creature.Id.Value, size), CustomMinimumSize = UiSizes.Square(size),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        row.AddChild(new Label { Text = Texts.Line("recruit.stack", ("number", count), ("name", creature.Name)) });
        return row;
    }

    internal static string Stock(RecruitmentOffer offer) =>
        Texts.Line("recruit.stock", ("stock", offer.Available), ("growth", offer.NextGrowth));

    internal static string Garrison(Town town) => Texts.Line("recruit.garrison", ("town", town.Name));

    internal static string Arrival(GameState state, CaravanRoute? route) =>
        route is null ? Texts.Line("caravan.blocked") : Texts.Line("caravan.arrival", ("day", state.Date.AbsoluteDay + route.Days));

    internal static SliderRequest Quantity(GameState state, RecruitmentOffer offer, string title, string action, string? destination, string arrival) =>
        Quantity(state, offer.Creature, offer.Available, offer.Each, title, action, destination, arrival, offer.NextGrowth);

    internal static SliderRequest Quantity(GameState state, CreatureDefinition creature, int available, ResourceSet price, string title,
        string action, string? destination, string arrival, int? growth = null)
    {
        var treasury = state.CurrentPlayer.Resources;
        var preview = new HBoxContainer();
        var face = Slot(creature, available, 72, UiFonts.AmountSize);
        face.CustomMinimumSize = ArmyBar.SlotSize;
        face.FocusMode = Control.FocusModeEnum.None;
        face.MouseFilter = Control.MouseFilterEnum.Ignore;
        preview.AddChild(face);
        var details = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        preview.AddChild(details);
        details.AddChild(new Label
        {
            Text = growth is { } n ? Texts.Line("recruit.stock", ("stock", available), ("growth", n))
                : Texts.Line("recruit.available", ("stock", available)),
            TooltipText = growth.HasValue ? Texts.Key("recruit.forecast") : "",
            ThemeTypeVariation = UiTheme.HeadingLabel,
        });
        if (destination is not null)
        {
            details.AddChild(new Label { Text = Texts.Line("recruit.into", ("destination", destination)) });
        }

        details.AddChild(new Label { Text = arrival });
        var quick = new List<SliderQuick>
        {
            new("1", creature.Name, 1),
            new(Texts.Key("market.half"), Texts.Line("recruit.half"), Math.Max(1, available / 2)),
        };
        if (growth is > 0 && growth <= available)
        {
            quick.Add(new SliderQuick(Texts.Line("recruit.week", ("growth", growth)), Texts.Line("recruit.forecast"), growth.Value));
        }

        return new SliderRequest(title, 1, available, Math.Max(1, TownRules.MaxAffordable(treasury, price, available)), action, price, treasury)
        {
            Preview = preview, Quick = quick, AmountFontSize = UiFonts.AmountSize,
        };
    }

    /// <summary>Both town screens offer the same destinations, preferring the garrison when both have room.</summary>
    internal static void InTown(Node anchor, ITownSectionHost panel, Town town, CreatureDefinition creature)
    {
        var state = panel.Session.State;
        var offer = RecruitmentOffer.InTown(state, town, creature);
        var hero = TownRules.VisitingHero(state, town);
        var garrisonFits = town.Garrison.CanAccept(creature.Id);
        var heroFits = hero?.Army.CanAccept(creature.Id) == true;
        if (offer.Available == 0 || (!garrisonFits && !heroFits))
        {
            panel.ShowStatus(Texts.Line(offer.Available == 0 ? "recruit.empty" : "recruit.full"));
            return;
        }

        var request = Quantity(state, offer, Texts.Line("recruit.title", ("name", creature.Name)), Texts.Key("recruit.hire"),
            null, Texts.Line("recruit.now")) with
        {
            ChoiceCaption = Texts.Key("recruit.destination"),
            Choices =
            [
                new SliderChoice(Garrison(town), garrisonFits, garrisonFits ? "" : Texts.Line("recruit.garrison.full")),
                new SliderChoice(hero?.Name ?? Texts.Line("recruit.visitor"), heroFits,
                    hero is null ? Texts.Line("recruit.absent") : heroFits ? "" : Texts.Line("recruit.hero.full", ("hero", hero.Name))),
            ],
            Choice = garrisonFits ? 0 : 1,
        };
        var player = state.CurrentPlayer.Id;
        SliderDialog.Open(anchor, request, (count, into) =>
            panel.Run(new RecruitCommand(player, town.Id, creature.Id, count, into == 1 ? hero?.Id : null)));
    }
}
