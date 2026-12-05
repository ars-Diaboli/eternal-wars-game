using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The tavern window's offers (ADR-060, ADR-081, ADR-296, ADR-481): the heroes for hire as large portraits, one picked, with Hire for the picked
/// hero under them, and beside them its sheet: its name, the faction's crest before its class and faction (ADR-433), primary stats, specialty,
/// skills with what each does, the preferred creature, and the troops it brings or, for a returning hero, its level and army.
/// </summary>
internal static class TavernCard
{
    /// <summary>A portrait's side in the offers' grid.</summary>
    private const int PortraitSize = 128;

    /// <summary>A stat's icon in the sheet's line of numbers.</summary>
    private const int StatIconSize = 32;

    /// <summary>The icon before a specialty, skill or creature line.</summary>
    private const int EntryIconSize = 40;

    /// <summary>The sheet's text column: wide enough for a skill's description on two or three lines.</summary>
    private const int TextWidth = 340;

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
        // Two columns, so the sheet fits the window: who the hero is and what it knows; what it fights with.
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Section * 2);
        sheet.AddChild(columns);
        var box = Column(columns);

        var name = new Label { Text = offer.Name };
        name.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        name.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
        box.AddChild(name);
        box.AddChild(Heraldry.Titled(offer.Town, $"{offer.Class}, {offer.Town}{(offer.Town == town.TownType ? " (native)" : "")}"));
        if (returning is not null)
        {
            box.AddChild(Text($"◆ Returns at level {returning.Level} with what it kept: skills, spells, artifacts and army", Returns));
        }

        var stats = returning is { } back
            ? $"Attack {back.Attack}   Defense {back.Defense}   Spell Power {back.SpellPower}   Knowledge {back.Knowledge}"
            : $"Attack {offer.Attack}   Defense {offer.Defense}   Spell Power {offer.SpellPower}   Knowledge {offer.Knowledge}";
        box.AddChild(HeroIcons.StatLine(stats, StatIconSize) ?? Text(stats)); // ADR-435

        box.AddChild(Heading("Specialty"));
        box.AddChild(Entry(HeroIcons.Specialty(offer.Specialty, EntryIconSize), offer.Specialty.Describe(state.Spells)));

        box.AddChild(Heading("Skills"));
        foreach (var (skill, level) in returning?.Skills.Levels ?? offer.StartingSkills)
        {
            box.AddChild(BuiltInSkills.Contains(skill)
                ? Entry(HeroIcons.Skill(skill, EntryIconSize), $"{level} {BuiltInSkills.Get(skill).Name}", BuiltInSkills.Get(skill).Description)
                : Entry(null, $"{level} {skill}"));
        }

        box = Column(columns);
        box.AddChild(Heading("Prefers"));
        var preferred = state.Creatures.TryGet(offer.PreferredCreature, out var creature) ? creature.Name : offer.PreferredCreature.Value;
        var prefers = Entry(CreatureIcons.Get(offer.PreferredCreature.Value, EntryIconSize), preferred,
            $"+{SkillEffects.PreferredAttack} Attack, +{SkillEffects.PreferredDefense} Defense and +{SkillEffects.PreferredSpeed} speed in its army");
        if (creature is not null)
        {
            prefers.WithInfo(detailed => InfoSheets.Creature(session.State, creature.Id, detailed));
        }

        box.AddChild(prefers);

        box.AddChild(Heading("Army"));
        if (returning is { } hero)
        {
            if (hero.Army.IsEmpty)
            {
                box.AddChild(Text("Comes back without an army.", Returns));
            }

            foreach (var (_, stack) in hero.Army.Stacks)
            {
                box.AddChild(Entry(CreatureIcons.Get(stack.Creature.Value, EntryIconSize), $"{stack.Count} {state.Creatures.Get(stack.Creature).Name}")
                    .WithInfo(detailed => InfoSheets.Creature(session.State, stack.Creature, detailed, InfoSheets.Known(stack))));
            }
        }
        else if (TavernRules.StarterStack(state, offer) is { } starter)
        {
            box.AddChild(Entry(CreatureIcons.Get(starter.Creature.Value, EntryIconSize), $"{starter.Count} {state.Creatures.Get(starter.Creature).Name}")
                .WithInfo(detailed => InfoSheets.Creature(session.State, starter.Creature, detailed, InfoSheets.Known(starter))));
        }
        else
        {
            box.AddChild(Text("Comes without an army."));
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
