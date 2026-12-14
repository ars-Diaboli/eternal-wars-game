using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// Recruitment (ADR-296, ADR-516): the built lines' creatures in a column, the picked one's <see cref="CreatureCard"/> and its portrait large,
/// the recruit dialog with its destination, and Recruit all with its summary before paying. The dwelling window shows one line's card large
/// with its building, the recruit buttons and Upgrade the dwelling.
/// </summary>
internal sealed class RecruitmentWindowSection(TownScreenPanel panel)
{
    /// <summary>
    /// Recruitment's and a dwelling's events beside every window's (the dwellings built, the governor's discount): who waits, the room in the
    /// garrison and the visiting hero's army, and what the owner can pay.
    /// </summary>
    internal void RecruitmentEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<TownCreaturesGrew>(events, e => panel.IsShown(e.Town))
            .OnArmies(events, panel)
            .OnHeroPresence(events, panel)
            .OnTreasury(events, panel);

    /// <summary>The cells of the quick recruitment row, as an army's slots: the built lines from the left, the rest empty.</summary>
    private const int QuickCells = 7;

    /// <summary>The quick recruitment row's portraits, loaded at the army slots' size so the cells stay sharp at their largest.</summary>
    private const int QuickPortraitSize = 60;

    /// <summary>
    /// The row as large as its frame lets it be: the cells share the frame's width, square, no taller than the frame and no larger than an
    /// army slot (<see cref="ArmyBar.SlotSize"/>), at the frame's bottom.
    /// </summary>
    internal void FitQuickRecruit()
    {
        var count = panel.QuickRecruit.GetChildCount();
        if (count == 0)
        {
            return;
        }

        var frame = panel.QuickRecruitFrame.Size;
        var side = Mathf.Clamp(Mathf.Min(Mathf.Floor((frame.X - ((count - 1) * UiSpacing.Cell)) / count), frame.Y), 16, ArmyBar.SlotSize.Y);
        foreach (var slot in panel.QuickRecruit.GetChildren().OfType<Control>())
        {
            slot.CustomMinimumSize = new Vector2(side, side);
        }

        panel.QuickRecruit.Size = Vector2.Zero; // shrinks to the cells
        panel.QuickRecruit.Position = new Vector2(0, frame.Y - side);
    }

    /// <summary>
    /// The bottom bar's quick recruitment row, as an army row of <see cref="QuickCells"/> cells: a built line's creature (the upgraded one once
    /// the dwelling is) with how many wait, a click opening its dwelling window to recruit them; the cells after the built lines empty. It
    /// changes with the dwellings and who waits only (Recruit all's state is the town buttons', ADR-545).
    /// </summary>
    internal void ShowQuickRecruit(Town town)
    {
        var state = panel.State;
        panel.QuickRecruit.ClearChildren(detach: true); // the old cells out now, or FitQuickRecruit counts them too and halves the new ones
        panel.QuickRecruit.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var built = TownRules.Lines(state, town).Where(l => town.DwellingLevel(l.Id) > 0).ToList();
        foreach (var line in built)
        {
            var shown = town.DwellingLevel(line.Id) >= 2 && line.UpgradesTo is { } up ? state.Creatures.Get(up) : line;
            var waiting = town.AvailableOf(line.Id);
            var slot = new Button { ThemeTypeVariation = UiTheme.SlotButton, ClipText = true };
            slot.SetMeta(AutoInput.LabelMeta, $"{line.Name} dwelling"); // the name scripts press it by
            slot.TooltipText = $"{waiting} {shown.Name} waiting (click: recruit them)";
            if (CreatureIcons.Get(shown.Id.Value, QuickPortraitSize) is { } portrait)
            {
                slot.Icon = portrait;
                slot.IconAlignment = HorizontalAlignment.Center;
                slot.ExpandIcon = true;
            }

            var count = new Label { Text = waiting.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Right };
            if (UiFonts.BodyBold is { } bold)
            {
                count.AddThemeFontOverride("font", bold);
            }

            SlotOverlay.Outline(count);
            slot.AddChild(SlotOverlay.Place(count, Control.LayoutPreset.BottomRight));
            var dwelling = line;
            slot.WithInfo(detailed => InfoSheets.Dwelling(panel.Session.State, town, dwelling, detailed));
            slot.Pressed += () => panel.ShowDwelling(dwelling.Id);
            panel.QuickRecruit.AddChild(slot);
        }

        for (var empty = built.Count; empty < QuickCells; empty++)
        {
            var slot = new Button { ThemeTypeVariation = UiTheme.SlotButton, Disabled = true, FocusMode = Control.FocusModeEnum.None };
            slot.SetMeta(AutoInput.LabelMeta, "—");
            panel.QuickRecruit.AddChild(slot);
        }

        FitQuickRecruit();
    }

    /// <summary>The recruitment window's large picture of the picked creature, as the portraits are painted (ADR-516).</summary>
    private const int RecruitPictureSize = 512;

    /// <summary>The line picked in the recruitment window, kept while the window rebuilds; null for the first built one.</summary>
    private CreatureId? _recruitPick;

    /// <summary>Whether the recruitment window shows the picked line's upgraded creature; null for the dwelling's own (upgraded once it is).</summary>
    private bool? _recruitUpgraded;

    /// <summary>The recruitment window's creature icons, loaded large enough for the cells at their largest (a fifth of a tall window).</summary>
    private const int RecruitIconSize = 160;

    /// <summary>
    /// Recruitment (ADR-516): on the left, over the window's whole height (the frame's <see cref="WindowFrame.Side"/>, the title beside it),
    /// the town's nine lines, a row per tier, the cells as large as five rows fill the column; the unbuilt ones faded, every one can be picked.
    /// Beside them the picked creature's card (base or upgraded) with Recruit and Recruit all; on the right its portrait large on its faction's
    /// backdrop.
    /// </summary>
    internal void FillRecruitment(Town town, VBoxContainer body)
    {
        var state = panel.State;
        var lines = TownRules.Lines(state, town);
        if (lines.Count == 0)
        {
            body.AddChild(TownScreenPanel.Note("This town has no dwellings."));
            return;
        }

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        body.AddChild(row);
        var details = new VBoxContainer { CustomMinimumSize = UiSizes.Width(CreatureCard.Width + 40) };
        details.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(details);
        var picture = new TextureRect
        {
            CustomMinimumSize = UiSizes.Square(RecruitPictureSize),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
        };
        var portrait = new TextureRect
        {
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        portrait.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        picture.AddChild(portrait);
        row.AddChild(picture);

        // The column the window's height gives: a row per tier, its cells sized when the column is (FitRecruitTiers).
        var tiers = lines.GroupBy(l => l.Tier).OrderBy(g => g.Key).ToList();
        var column = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", UiSpacing.Cell);
        column.AddChild(rows);
        panel.Window?.Side = column;

        var shown = lines.FirstOrDefault(l => l.Id == _recruitPick) ?? lines.FirstOrDefault(l => town.DwellingLevel(l.Id) > 0) ?? lines[0];
        var group = new ButtonGroup { AllowUnpress = false };
        var slots = new List<Button>();
        foreach (var tier in tiers)
        {
            var cells = new HBoxContainer();
            cells.AddThemeConstantOverride("separation", UiSpacing.Cell);
            rows.AddChild(cells);
            foreach (var line in tier)
            {
                var slot = RecruitSlot(town, line, group, line == shown);
                var picked = line;
                slot.Pressed += () =>
                {
                    if (_recruitPick != picked.Id)
                    {
                        (_recruitPick, _recruitUpgraded) = (picked.Id, null);
                        ShowRecruitLine(town, picked, details, picture, portrait);
                    }
                };
                cells.AddChild(slot);
                slots.Add(slot);
            }
        }

        var across = tiers.Max(t => t.Count());
        void FitRecruitTiers()
        {
            var side = Mathf.Max(32, Mathf.Floor((column.Size.Y - ((tiers.Count - 1) * UiSpacing.Cell)) / tiers.Count));
            foreach (var slot in slots)
            {
                slot.CustomMinimumSize = new Vector2(side, side);
            }

            column.CustomMinimumSize = new Vector2((across * side) + ((across - 1) * UiSpacing.Cell), 0);
            rows.Size = Vector2.Zero; // shrinks to the cells
        }

        column.Resized += FitRecruitTiers;
        FitRecruitTiers();
        ShowRecruitLine(town, shown, details, picture, portrait);
    }

    /// <summary>
    /// A line's cell in the recruitment window: its creature (the upgraded one once the dwelling is) with how many wait, or faded with no count
    /// while the dwelling is not built; a toggle of <paramref name="group"/>, its rim in the player's colour when picked.
    /// </summary>
    private Button RecruitSlot(Town town, CreatureDefinition line, ButtonGroup group, bool picked)
    {
        var state = panel.State;
        var level = town.DwellingLevel(line.Id);
        var face = level >= 2 && line.UpgradesTo is { } up ? state.Creatures.Get(up) : line;
        var waiting = town.AvailableOf(line.Id);
        var slot = new Button
        {
            ThemeTypeVariation = UiTheme.SlotButton,
            ToggleMode = true,
            ButtonGroup = group,
            TooltipText = level == 0 ? $"{face.Name}: not built (build the dwelling in the Hall)" : $"{face.Name}: {waiting} waiting",
        };
        slot.SetMeta(AutoInput.LabelMeta, line.Name); // the name scripts press it by
        if (CreatureIcons.Get(face.Id.Value, RecruitIconSize) is { } icon)
        {
            slot.Icon = icon;
            slot.IconAlignment = HorizontalAlignment.Center;
            slot.ExpandIcon = true;
        }

        if (level == 0)
        {
            slot.Modulate = UiTheme.DimmedInactive; // faded, but it can be picked to read its card
        }
        else
        {
            var count = new Label { Text = waiting.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Right };
            if (UiFonts.BodyBold is { } bold)
            {
                count.AddThemeFontOverride("font", bold);
            }

            SlotOverlay.Outline(count);
            slot.AddChild(SlotOverlay.Place(count, Control.LayoutPreset.BottomRight));
        }

        UiFrames.Bevel(slot, BevelKind.Slot).SelectedTint = Palette.ForPlayer(state, panel.Player); // the picked line's rim, in the player's colour
        slot.SetPressedNoSignal(picked);
        return slot;
    }

    /// <summary>
    /// The picked line in the recruitment window: its card, Recruit for the creature the card shows (the upgraded ones only from an upgraded
    /// dwelling) and Recruit all, and the shown creature's portrait on its backdrop, in place of the line shown before.
    /// </summary>
    private void ShowRecruitLine(Town town, CreatureDefinition line, VBoxContainer details, TextureRect picture, TextureRect portrait)
    {
        foreach (var child in details.GetChildren())
        {
            details.RemoveChild(child);
            child.QueueFree();
        }

        var state = panel.State;
        var level = town.DwellingLevel(line.Id);
        var card = new CreatureCard(state, line, town, panel.Treasury, _recruitUpgraded ?? level >= 2, portrait: false, tier: false);
        details.AddChild(card);
        details.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });

        var recruit = new VBoxContainer();
        recruit.AddThemeConstantOverride("separation", UiSpacing.Gap);
        details.AddChild(recruit);
        void Show(CreatureDefinition creature)
        {
            picture.Texture = CreatureIcons.Backdrop(creature, RecruitPictureSize);
            portrait.Texture = CreatureIcons.Get(creature.Id.Value, RecruitPictureSize);
            foreach (var child in recruit.GetChildren())
            {
                recruit.RemoveChild(child);
                child.QueueFree();
            }

            var button = RecruitButton(town, line, () => creature, $"Recruit {creature.Name}");
            if (level == 0)
            {
                button.Disabled = true;
                button.TooltipText = "Not built: build the dwelling in the Hall.";
            }
            else if (creature != line && level < 2)
            {
                button.Disabled = true;
                button.TooltipText = $"Upgrade the dwelling to recruit {creature.Name}.";
            }

            recruit.AddChild(button);
            var plan = TownPlans.Recruit(state, town);
            var all = new Button
            {
                Text = "Recruit all",
                Disabled = plan.IsEmpty,
                TooltipText = plan.IsEmpty ? "Nothing waits that you can pay for and find room for." : $"The most of every line, top tier first: {ResourceIcons.Describe(plan.Cost)}",
            };
            all.Pressed += () => RecruitAll(town);
            recruit.AddChild(all);
        }

        card.UpgradedChanged += upgraded =>
        {
            _recruitUpgraded = upgraded;
            Show(card.Shown);
        };
        Show(card.Shown);
    }

    /// <summary>The dwelling window: the line's card, its building, recruiting base or upgraded, and the dwelling's next level.</summary>
    internal void FillDwelling(Town town, VBoxContainer body)
    {
        var state = panel.State;
        if (panel.Dwelling is not { } id || TownRules.Lines(state, town).FirstOrDefault(l => l.Id == id) is not { } line)
        {
            body.AddChild(TownScreenPanel.Note("This town has no such dwelling."));
            return;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        var card = new CreatureCard(state, line, town, panel.Treasury) { CustomMinimumSize = new Vector2(CreatureCard.Width + 80, 0) };
        row.AddChild(card);
        var side = new VBoxContainer();
        var level = town.DwellingLevel(line.Id);
        var status = BuildingTree.DwellingStatus(state, town, line);
        var next = TownRules.NextDwellingLevel(state, town, line);
        var refusal = TownRules.CheckDwelling(state, town, line.Id);
        var tile = new BuildingTile($"{line.Name} dwelling", next is null ? level : level + 1, line.UpgradesTo is null ? 1 : 2, status,
            next is null ? null : TownRules.BuildCost(state, town, next), panel.Treasury, HallWindowSection.TileTooltip(status, refusal));
        tile.WithInfo(detailed => InfoSheets.Dwelling(panel.Session.State, town, line, detailed));
        side.AddChild(tile);
        if (level > 0)
        {
            side.AddChild(RecruitButton(town, line, () => line, $"Recruit {line.Name}"));
            if (level >= 2 && line.UpgradesTo is { } up)
            {
                var upgraded = state.Creatures.Get(up);
                side.AddChild(RecruitButton(town, line, () => upgraded, $"Recruit {upgraded.Name}"));
            }
        }

        if (next is not null)
        {
            var build = new Button
            {
                Text = level == 0 ? "Build the dwelling" : "Upgrade the dwelling",
                Disabled = refusal is not null,
                TooltipText = refusal ?? "",
            }.WithCost(TownRules.BuildCost(state, town, next), treasury: panel.Treasury);
            build.Pressed += () => panel.Run(new BuildDwellingCommand(panel.Player, town.Id, line.Id));
            side.AddChild(build);
        }

        row.AddChild(side);
        body.AddChild(row);
    }

    /// <summary>A line's Recruit button: greyed while nothing waits; it opens the recruit dialog for the creature <paramref name="creature"/> gives.</summary>
    private Button RecruitButton(Town town, CreatureDefinition line, Func<CreatureDefinition> creature, string text)
    {
        var waiting = town.AvailableOf(line.Id);
        var hero = TownRules.VisitingHero(panel.State, town);
        var room = town.Garrison.CanAccept(creature().Id) || hero?.Army.CanAccept(creature().Id) == true;
        var button = new Button
        {
            Text = text,
            Disabled = waiting == 0 || !room,
            TooltipText = waiting == 0 ? "Nobody waits: more come on Monday." : !room ? "Neither the garrison nor a visiting hero has room for them." : $"{waiting} waiting",
        };
        button.Pressed += () => Recruit(town, line, creature());
        return button;
    }

    /// <summary>
    /// The recruit dialog (<see cref="SliderDialog"/>): how many, and into the garrison or the visiting hero, preselected to where the creature
    /// fits (the garrison first).
    /// </summary>
    private void Recruit(Town town, CreatureDefinition line, CreatureDefinition creature)
    {
        var state = panel.State;
        var available = town.AvailableOf(line.Id);
        if (available == 0)
        {
            return;
        }

        var cost = TownRules.CreatureCost(state, town, creature);
        var hero = TownRules.VisitingHero(state, town);
        var garrisonFits = town.Garrison.CanAccept(creature.Id);
        var heroFits = hero?.Army.CanAccept(creature.Id) == true;
        var request = new SliderRequest(
            $"Recruit {creature.Name}", 1, available, Math.Max(1, TownRules.MaxAffordable(panel.Treasury, cost, available)), "Recruit", cost, panel.Treasury, n => $"{n} of {available}")
        {
            ChoiceCaption = "Into",
            Choices =
            [
                new SliderChoice("Garrison", garrisonFits, garrisonFits ? "" : "The garrison has no room for them."),
                new SliderChoice(hero is null ? "Visiting hero" : hero.Name, heroFits, hero is null ? "No hero is visiting." : heroFits ? "" : $"{hero.Name} has no room for them."),
            ],
            Choice = garrisonFits || !heroFits ? 0 : 1,
        };
        SliderDialog.Open(panel, request, (count, into) =>
            panel.Run(new RecruitCommand(panel.Player, town.Id, creature.Id, count, into == 1 ? hero?.Id : null)));
    }

    /// <summary>Recruit all (ADR-296): the plan's lines and total, then <see cref="RecruitManyCommand"/>.</summary>
    internal void RecruitAll(Town town)
    {
        var state = panel.State;
        var plan = TownPlans.Recruit(state, town);
        if (plan.IsEmpty)
        {
            panel.Status.Text = "Nothing waits that you can pay for and find room for.";
            return;
        }

        var hero = TownRules.VisitingHero(state, town);
        var body = new VBoxContainer();
        foreach (var order in plan.Orders)
        {
            var into = order.Hero is null ? "the garrison" : hero?.Name ?? "the visiting hero";
            body.AddChild(new Label { Text = $"{order.Count} {state.Creatures.Get(order.Creature).Name} into {into}" });
        }

        var total = new HBoxContainer();
        total.AddChild(new Label { Text = "Total", ThemeTypeVariation = UiTheme.QuietLabel });
        total.AddChild(new CostLabel(plan.Cost, panel.Treasury));
        body.AddChild(total);
        ConfirmDialog.Open(panel, "Recruit all", body, "Recruit", () => panel.Run(new RecruitManyCommand(panel.Player, town.Id, plan.Orders)));
    }
}
