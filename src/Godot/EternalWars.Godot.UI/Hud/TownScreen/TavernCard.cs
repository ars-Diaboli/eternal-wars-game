using EternalWars.Core.Domain.Armies;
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
/// card without the portrait (ADR-508: the crest, name, level and class; the stats, then experience, mana and movement as stats, then the
/// preferred creature, specialty and starting spell), beside it its skills by whole groups as there over its artifacts (the spell book and war
/// machine with it), and under the card its army as the town's rows show one.
/// </summary>
internal static class TavernCard
{
    /// <summary>A portrait's side in the offers' grid.</summary>
    private const int PortraitSize = 128;

    /// <summary>A skill's icon in the card's skill rows.</summary>
    private const int SkillIconSize = 64;

    /// <summary>An artifact's or machine's icon.</summary>
    private const int TileIconSize = SkillIconSize; // the artifacts as large as the skills (ADR-512)

    /// <summary>A skill's or artifact's tile: its icon in the slot frame.</summary>
    private const int Tile72 = SkillIconSize + 8;

    /// <summary>The skill rows the sheet shows before they scroll (ADR-512): three groups, as tall as the card beside them.</summary>
    private const int SkillRows = 3;

    /// <summary>A text line's width in the sheet's columns.</summary>
    private const int TextWidth = 240;

    private static readonly Color Returns = new(0.7f, 0.9f, 1f);

    /// <summary>
    /// The offers (at least one) as portraits, two to a row, beside the sheet of <paramref name="picked"/> (the first when it is not offered);
    /// a click on a portrait picks it and tells <paramref name="pick"/>, so the window keeps it when it is built again. <paramref name="status"/>
    /// gets what a hire did; a click on the spell book's tile asks <paramref name="openBook"/> to open the hero's book (ADR-508).
    /// </summary>
    internal static Control Offers(GameSession session, Town town, IReadOnlyList<HeroDefinition> offers, HeroTypeId? picked, Action<HeroTypeId> pick,
        Action<string> status, Action<Hero> openBook)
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
                TooltipText = $"{offer.Name}: {offer.Class}, {BuiltInMapObjects.TownName(offer.Town)}{(returning is null ? "" : $", returns at level {returning.Level}")}",
            }.WithInfo(detailed => InfoSheets.TavernHero(session.State, player, town, offer, detailed));
            UiFrames.Bevel(portrait, BevelKind.Slot).SelectedTint = Palette.ForPlayer(state, player); // the hero list's rim, in the player's colour
            portrait.SetPressedNoSignal(offer == shown);
            portrait.Pressed += () =>
            {
                pick(offer.Id);
                Fill(sheet, hiring, session, town, offer, status, openBook);
            };
            grid.AddChild(portrait);
        }

        Fill(sheet, hiring, session, town, shown, status, openBook);
        return row;
    }

    /// <summary>Puts <paramref name="offer"/>'s sheet in <paramref name="sheet"/> and its Hire in <paramref name="hiring"/>, in place of what they showed.</summary>
    private static void Fill(PanelContainer sheet, VBoxContainer hiring, GameSession session, Town town, HeroDefinition offer, Action<string> status,
        Action<Hero> openBook)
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
        // The hero screen's card beside the skills; under them the army, under it the artifacts (ADR-512). Every box keeps its size whatever the
        // hero has, so nothing moves from one hero to the next: the skills scroll up and down, the artifacts sideways.
        // The page in the middle of the sheet, so its padding is the same on both sides; the card's column takes what the army's width leaves
        // beside the skills, so the skills' right edge is the army's last slot's (ADR-512).
        var page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        page.AddThemeConstantOverride("separation", UiSpacing.Gap);
        sheet.AddChild(page);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Section);
        page.AddChild(columns);
        var skillScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
        };
        var scrollBar = skillScroll.GetVScrollBar().GetCombinedMinimumSize().X;
        const float armyWidth = Army.SlotCount * Tile72 + (Army.SlotCount - 1) * UiSpacing.Cell; // ArmyBar.SlotSize slots, a cell apart
        const float skillsWidth = 3 * Tile72 + 2 * UiSpacing.Cell;
        var box = Column(columns);
        box.CustomMinimumSize = new Vector2(armyWidth - UiSpacing.Section - skillsWidth - scrollBar, 0);
        box.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var card = new HeroPortraitCard(prospect: true); // no portrait: the offers show it (ADR-508)
        card.Header!.AddChild(Identity(offer, hero));
        card.Show(state, hero);
        box.AddChild(card);
        if (returning is not null)
        {
            // Under Hire, so the sheet keeps its height.
            hiring.AddChild(Text($"◆ Returns at level {returning.Level} with what it kept: skills, spells, artifacts and army", Returns));
        }

        // Right of the card: the skills, as on the hero screen each group the hero has as a row of its three skills, the ones not learned dimmed;
        // SkillRows rows show, more scroll.
        box = Section(columns, "Skills");
        box.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        // The bar's room on the left of the tiles, which stand at the right edge while nothing scrolls.
        skillScroll.CustomMinimumSize = new Vector2(skillsWidth + scrollBar, SkillRows * Tile72 + (SkillRows - 1) * UiSpacing.Cell);
        var skillsRow = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.End };
        var skills = new GridContainer { Columns = 3 };
        skills.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        skills.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        foreach (var row in HeroSkillTable.Of(hero))
        {
            foreach (var cell in row.Skills)
            {
                skills.AddChild(HeroSkillIconsSection.Cell(hero, row, cell, SkillIconSize));
            }
        }

        skillsRow.AddChild(skills);
        skillScroll.AddChild(skillsRow); // no spells section: the card shows the starting spell beside the specialty (ADR-508)
        box.AddChild(skillScroll);

        // The army as the town's rows show one, under the card and the skills.
        Section(page, "Army").AddChild(ArmyRow(session, hero));

        // The artifacts in one row as wide as the army's, scrolling sideways when they do not fit; the row's height keeps room for the bar.
        var artifacts = Section(page, "Artifacts");
        var gearScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.Fill,
        };
        gearScroll.CustomMinimumSize = UiSizes.Height(Tile72) + new Vector2(0, gearScroll.GetHScrollBar().GetCombinedMinimumSize().Y);
        var gear = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        gear.AddThemeConstantOverride("separation", UiSpacing.Cell);
        gearScroll.AddChild(gear);
        artifacts.AddChild(gearScroll);
        if (hero.HasSpellBook)
        {
            // A click opens the book as the hero screen's does (ADR-508).
            var book = Tile(UiIcons.Get(UiIcon.SpellBook, TileIconSize), "Spell book", "Spell book: click to open it");
            book.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            book.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    openBook(hero);
                    book.AcceptEvent();
                }
            };
            gear.AddChild(book);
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

        if (gear.GetChildCount() == 0)
        {
            gear.AddChild(Text("None."));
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

    /// <summary>The army's seven slots as the town's garrison row shows them, only to look at: a right or double click opens a stack's information.</summary>
    private static ArmyBar ArmyRow(GameSession session, Hero hero)
    {
        var group = new ArmyBarGroup
        {
            Move = (_, _, _) => null,
            Run = _ => false,
            Info = (at, detailed) => hero.Army[at.Slot] is { } stack
                ? InfoSheets.Creature(session.State, stack.Creature, detailed, InfoSheets.Known(stack))
                : null,
        };
        var bar = new ArmyBar(group, hero.Id) { ShowsHero = false, ReadOnly = true, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        bar.Show(session.State, hero.Army, hero);
        return bar;
    }

    /// <summary>The hero screen's header (ADR-481): the faction's crest (the faction in its tooltip), beside it the name and "Level 1 Mage".</summary>
    private static HBoxContainer Identity(HeroDefinition offer, Hero hero)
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
        identity.AddChild(lines);
        return identity;
    }

    /// <summary>An artifact's or machine's tile as the hero screen frames them: the icon (its initials until drawn), the name in the tooltip.</summary>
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

    /// <summary>A heading tight over what it heads, in <paramref name="parent"/>; the box to put that in.</summary>
    private static VBoxContainer Section(BoxContainer parent, string heading)
    {
        var section = new VBoxContainer();
        section.AddThemeConstantOverride("separation", 2);
        section.AddChild(Heading(heading));
        parent.AddChild(section);
        return section;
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
}
