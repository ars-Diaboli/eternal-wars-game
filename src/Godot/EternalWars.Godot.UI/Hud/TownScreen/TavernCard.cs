using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The tavern window's offers (ADR-060, ADR-081, ADR-296, ADR-481): the heroes for hire as large portraits, one picked, with Hire for the picked
/// hero under them, and beside them its sheet (ADR-500), the hero as hiring brings it (<see cref="TavernRules.Prospect"/>): the hero screen's
/// card (the crest, name, level, class and faction; the portrait, stats, preferred creature, specialty and bars), its skills by whole groups as
/// there and its spells, then its artifacts (the spell book and war machine with it) and its army.
/// </summary>
internal static class TavernCard
{
    /// <summary>A portrait's side in the offers' grid.</summary>
    private const int PortraitSize = 128;

    /// <summary>The hero card's width, as on the hero screen.</summary>
    private const int CardWidth = 380;

    /// <summary>A skill's icon in the card's skill rows.</summary>
    private const int SkillIconSize = 64;

    /// <summary>A spell's, artifact's or machine's icon.</summary>
    private const int TileIconSize = 48;

    /// <summary>The icon before a creature line.</summary>
    private const int EntryIconSize = 40;

    /// <summary>A text line's width in the sheet's columns.</summary>
    private const int TextWidth = 240;

    private static readonly Color Returns = new(0.7f, 0.9f, 1f);

    /// <summary>
    /// The offers (at least one) as portraits, two to a row, beside the sheet of <paramref name="picked"/> (the first when it is not offered);
    /// a click on a portrait picks it and tells <paramref name="pick"/>, so the window keeps it when it is built again. <paramref name="status"/>
    /// gets what a hire did.
    /// </summary>
    internal static Control Offers(GameSession session, Town town, IReadOnlyList<HeroDefinition> offers, HeroTypeId? picked, Action<HeroTypeId> pick,
        Action<string> status)
    {
        var state = session.State;
        var player = state.CurrentPlayer.Id;
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        // The portraits, and under them, at the sheet's foot, Hire for the picked one.
        var left = new VBoxContainer();
        left.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(left);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Gap);
        left.AddChild(grid);
        left.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = UiSizes.Height(UiSpacing.Section) });
        var hiring = new VBoxContainer();
        hiring.AddThemeConstantOverride("separation", UiSpacing.Gap);
        left.AddChild(hiring);
        var sheet = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(sheet);

        var shown = offers.FirstOrDefault(o => o.Id == picked) ?? offers[0];
        var group = new ButtonGroup { AllowUnpress = false };
        foreach (var offer in offers)
        {
            var returning = TavernRules.Returning(state, player, offer.Id);
            var portrait = new Button
            {
                Text = offer.Name,
                Icon = HeroIcons.PortraitOrPlaceholder(returning?.PortraitHero ?? offer.Id, offer.Name, PortraitSize),
                ExpandIcon = false,
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                ToggleMode = true,
                ButtonGroup = group,
                CustomMinimumSize = UiSizes.Width(PortraitSize + (2 * UiSpacing.Gap)),
                TooltipText = $"{offer.Name}: {offer.Class}, {offer.Town}{(returning is null ? "" : $", returns at level {returning.Level}")}",
            }.WithInfo(detailed => InfoSheets.TavernHero(session.State, player, town, offer, detailed));
            UiFrames.Bevel(portrait, BevelKind.Slot).SelectedTint = Palette.ForPlayer(state, player); // the hero list's rim, in the player's colour
            portrait.SetPressedNoSignal(offer == shown);
            portrait.Pressed += () =>
            {
                pick(offer.Id);
                Fill(sheet, hiring, session, town, offer, status);
            };
            grid.AddChild(portrait);
        }

        Fill(sheet, hiring, session, town, shown, status);
        return row;
    }

    /// <summary>Puts <paramref name="offer"/>'s sheet in <paramref name="sheet"/> and its Hire in <paramref name="hiring"/>, in place of what they showed.</summary>
    private static void Fill(PanelContainer sheet, VBoxContainer hiring, GameSession session, Town town, HeroDefinition offer, Action<string> status)
    {
        foreach (var child in sheet.GetChildren().Concat(hiring.GetChildren()))
        {
            child.GetParent().RemoveChild(child);
            child.QueueFree();
        }

        var state = session.State;
        var player = state.CurrentPlayer.Id;
        var returning = TavernRules.Returning(state, player, offer.Id);
        var hero = TavernRules.Prospect(state, player, town, offer); // as hiring brings it (ADR-500)
        // Three columns, so the sheet fits the window without scrolling: the hero screen's card; what the hero knows; what it carries and leads.
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Section * 2);
        sheet.AddChild(columns);
        var box = Column(columns);
        box.CustomMinimumSize = UiSizes.Width(CardWidth);

        var card = new HeroPortraitCard();
        card.Header!.AddChild(Identity(offer, hero, town));
        card.Show(state, hero);
        box.AddChild(card);
        if (returning is not null)
        {
            box.AddChild(Text($"◆ Returns at level {returning.Level} with what it kept: skills, spells, artifacts and army", Returns));
        }

        box = Column(columns);
        box.AddChild(Heading("Skills"));
        // The secondary skills as on the hero screen: each group the hero has as a row of its three skills, the ones not learned dimmed.
        var skills = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        skills.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        skills.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        foreach (var row in HeroSkillTable.Of(hero))
        {
            foreach (var cell in row.Skills)
            {
                skills.AddChild(HeroSkillIconsSection.Cell(hero, row, cell, SkillIconSize));
            }
        }

        box.AddChild(skills);

        box.AddChild(Heading("Spells"));
        var spells = Tiles();
        foreach (var (id, rank) in hero.Spells.OrderBy(s => s.Key.Value, StringComparer.Ordinal))
        {
            var spell = state.Spells.Get(id);
            spells.AddChild(Tile(SpellIcons.Get(id, TileIconSize), spell.Name, $"{spell.Name}, rank {rank}")
                .WithInfo(detailed => InfoSheets.Spell(session.State, id, rank, detailed, hero)));
        }

        box.AddChild(spells.GetChildCount() > 0 ? spells
            : Text(hero.HasSpellBook ? "A spell book without spells yet." : "No spell book: it casts no spells."));

        box = Column(columns);
        box.AddChild(Heading("Artifacts"));
        var gear = Tiles();
        if (hero.HasSpellBook)
        {
            gear.AddChild(Tile(UiIcons.Get(UiIcon.SpellBook, TileIconSize), "Spell book", "Spell book: holds the spells the hero knows"));
        }

        foreach (var slot in Enum.GetValues<WarMachineSlot>().Where(hero.WarMachines.Contains))
        {
            var name = TownRules.WarMachineName(state, hero, slot);
            gear.AddChild(Tile(HeroIcons.Machine(state, hero, slot, TileIconSize, IconStyle.Coloured), name, name));
        }

        foreach (var id in hero.Artifacts.AllWorn.Select(w => w.Id).Concat(hero.Artifacts.Backpack))
        {
            var artifact = state.Artifacts.Get(id);
            gear.AddChild(Tile(ArtifactLook.Icon(artifact, TileIconSize), artifact.Name, $"{artifact.Name} ({ArtifactLook.Name(ArtifactRarities.Of(artifact))})")
                .WithInfo(detailed => InfoSheets.Artifact(session.State, id, detailed)));
        }

        box.AddChild(gear.GetChildCount() > 0 ? gear : Text("None."));

        box.AddChild(Heading("Army"));
        if (hero.Army.IsEmpty)
        {
            box.AddChild(Text(returning is null ? "Comes without an army." : "Comes back without an army.", returning is null ? null : Returns));
        }

        foreach (var (_, stack) in hero.Army.Stacks)
        {
            box.AddChild(Entry(CreatureIcons.Get(stack.Creature.Value, EntryIconSize), $"{stack.Count} {state.Creatures.Get(stack.Creature).Name}")
                .WithInfo(detailed => InfoSheets.Creature(session.State, stack.Creature, detailed, InfoSheets.Known(stack))));
        }

        var refusal = TavernRules.CheckHire(state, town, offer.Id);
        var hire = new Button
            {
                Text = "Hire",
                Disabled = refusal is not null,
                TooltipText = refusal ?? $"{offer.Name} appears at the town's entrance.",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            }
            .WithCost(TavernRules.HeroCost, treasury: state.CurrentPlayer.Resources)
            .WithInfo(detailed => InfoSheets.TavernHero(session.State, player, town, offer, detailed));
        hire.Pressed += () =>
        {
            var result = session.Execute(new HireHeroCommand(session.State.CurrentPlayer.Id, town.Id, offer.Id));
            status(result.IsAccepted ? $"{offer.Name} joins you." : $"Refused: {result.Error}");
        };
        hiring.AddChild(hire);
        if (refusal is not null)
        {
            // As wide as the portraits above it, wrapping there.
            var refused = new Label { Text = refusal, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(1) };
            refused.AddThemeColorOverride("font_color", UiTheme.TextRefusal);
            hiring.AddChild(refused);
        }
    }

    /// <summary>The hero screen's header (ADR-481): the faction's crest, beside it the name, "Level 1 Mage" and the faction, "(native)" for the town's own.</summary>
    private static HBoxContainer Identity(HeroDefinition offer, Hero hero, Town town)
    {
        var identity = new HBoxContainer();
        identity.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var faction = BuiltInMapObjects.TownName(offer.Town);
        if (Heraldry.Crest(offer.Town, Heraldry.TitleSize) is { } crest)
        {
            identity.AddChild(new TextureRect
            {
                Texture = crest,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = new Vector2(Heraldry.TitleSize, Heraldry.TitleSize),
                MouseFilter = Control.MouseFilterEnum.Pass,
                TooltipText = faction,
            });
        }

        var lines = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", 0);
        var name = new Label { Text = hero.Name, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        name.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        name.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
        lines.AddChild(name);
        var level = new Label { Text = $"Level {hero.Level} {hero.Class}" };
        level.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        lines.AddChild(level);
        lines.AddChild(new Label { Text = faction + (offer.Town == town.TownType ? " (native)" : ""), ThemeTypeVariation = UiTheme.QuietLabel });
        identity.AddChild(lines);
        return identity;
    }

    /// <summary>A wrapping row of tiles.</summary>
    private static HFlowContainer Tiles()
    {
        var tiles = new HFlowContainer { CustomMinimumSize = UiSizes.Width(3 * (SkillIconSize + 8) + 2 * UiSpacing.Cell) };
        tiles.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        tiles.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        return tiles;
    }

    /// <summary>A spell's, artifact's or machine's tile as the hero screen frames them: the icon (its initials until drawn), the name in the tooltip.</summary>
    private static PanelContainer Tile(Texture2D? icon, string name, string tooltip)
    {
        var tile = new PanelContainer { CustomMinimumSize = UiSizes.Square(TileIconSize + 8), MouseFilter = Control.MouseFilterEnum.Stop, TooltipText = tooltip };
        tile.SetMeta(AutoInput.LabelMeta, name);
        tile.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
        tile.AddChild(icon is not null
            ? new TextureRect { Texture = icon, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = Control.MouseFilterEnum.Pass }
            : new Label
            {
                Text = ArtifactLook.Initials(name), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
        return tile;
    }

    private static VBoxContainer Column(HBoxContainer columns)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", UiSpacing.Gap);
        columns.AddChild(column);
        return column;
    }

    private static Label Heading(string text) => new() { Text = text, ThemeTypeVariation = UiTheme.QuietLabel };

    private static Label Text(string text, Color? colour = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(TextWidth) };
        if (colour is { } own)
        {
            label.AddThemeColorOverride("font_color", own);
        }

        return label;
    }

    /// <summary>A line with its icon before it (none: the icon's room left empty) and, under the line, what it does in the quiet colour.</summary>
    private static HBoxContainer Entry(Texture2D? icon, string line, string? detail = null)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(new TextureRect
        {
            Texture = icon,
            CustomMinimumSize = new Vector2(EntryIconSize, EntryIconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        text.AddThemeConstantOverride("separation", 0);
        text.AddChild(Text(line));
        if (detail is not null)
        {
            text.AddChild(new Label
            {
                Text = detail,
                ThemeTypeVariation = UiTheme.QuietLabel,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = UiSizes.Width(TextWidth),
            });
        }

        row.AddChild(text);
        return row;
    }
}
