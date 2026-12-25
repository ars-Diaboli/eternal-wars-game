using EternalWars.Core.Domain.Localisation;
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
            var slot = RecruitControls.Slot(shown, waiting, QuickPortraitSize);
            slot.SetMeta(AutoInput.LabelMeta, $"{line.Name} dwelling");
            slot.TooltipText = Texts.Line("town.recruitment-window.waiting-tip", ("count", waiting), ("creature", shown.Name));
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
            body.AddChild(TownScreenPanel.Note(Texts.Line("town.recruitment-window.none")));
            return;
        }

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        body.AddChild(row);
        var details = new VBoxContainer { CustomMinimumSize = UiSizes.Width(CreatureCard.Width + 40) };
        details.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(details);
        // Keep the entire painting and both buttons above the armies at minimum window height.
        var pictureSize = Mathf.Clamp((int)panel.Window!.CustomMinimumSize.Y - 88, 256, RecruitPictureSize);
        var picture = new TextureRect
        {
            CustomMinimumSize = UiSizes.Square(pictureSize),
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
        var slot = RecruitControls.Slot(face, level > 0 ? waiting : null, RecruitIconSize);
        slot.ToggleMode = true;
        slot.ButtonGroup = group;
        slot.TooltipText = level == 0 ? Texts.Line("town.recruitment-window.slot-unbuilt", ("creature", face.Name))
            : Texts.Line("town.recruitment-window.slot", ("creature", face.Name), ("count", waiting));
        slot.SetMeta(AutoInput.LabelMeta, line.Name);
        if (level == 0)
        {
            slot.Modulate = UiTheme.DimmedInactive;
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

            var button = RecruitButton(town, line, creature);
            if (level == 0)
            {
                button.Disabled = true;
                button.TooltipText = Texts.Key("town.recruitment-window.not-built");
            }
            else if (creature != line && level < 2)
            {
                button.Disabled = true;
                button.TooltipText = Texts.Line("town.recruitment-window.upgrade-first", ("creature", creature.Name));
            }

            recruit.AddChild(button);
            var plan = TownPlans.Recruit(state, town);
            var all = new Button
            {
                Text = Texts.Key("recruit.all"),
                Disabled = plan.IsEmpty,
                TooltipText = RecruitAllHint(plan),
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
            body.AddChild(TownScreenPanel.Note(Texts.Line("town.recruitment-window.no-such-dwelling")));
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
        var refusal = TownRules.CheckDwelling(state, town, line.Id)?.Text;
        var tile = new BuildingTile(Texts.Line("town.hall-window.dwelling", ("creature", line.Name)), BuildingIcons.Dwelling(line.Id.Value),
            next is null ? level : level + 1, line.UpgradesTo is null ? 1 : 2, status,
            next is null ? null : TownRules.BuildCost(state, town, next), panel.Treasury, HallWindowSection.TileTooltip(status, refusal));
        tile.WithInfo(detailed => InfoSheets.Dwelling(panel.Session.State, town, line, detailed));
        side.AddChild(tile);
        if (level > 0)
        {
            side.AddChild(RecruitButton(town, line, line));
            if (level >= 2 && line.UpgradesTo is { } up)
            {
                side.AddChild(RecruitButton(town, line, state.Creatures.Get(up)));
            }
        }

        if (next is not null)
        {
            var build = new Button
            {
                Text = level == 0 ? Texts.Key("town.recruitment-window.build") : Texts.Key("town.recruitment-window.upgrade"),
                Disabled = refusal is not null,
                TooltipText = refusal ?? "",
            }.WithCost(TownRules.BuildCost(state, town, next), treasury: panel.Treasury);
            build.Pressed += () => panel.Run(new BuildDwellingCommand(panel.Player, town.Id, line.Id));
            side.AddChild(build);
        }

        row.AddChild(side);
        body.AddChild(row);
    }

    /// <summary>Open the shared picker for the chosen creature while its line has stock and an army has room.</summary>
    private Button RecruitButton(Town town, CreatureDefinition line, CreatureDefinition creature)
    {
        var waiting = town.AvailableOf(line.Id);
        var hero = TownRules.VisitingHero(panel.State, town);
        var room = town.Garrison.CanAccept(creature.Id) || hero?.Army.CanAccept(creature.Id) == true;
        var button = new Button
        {
            Text = Texts.Line("recruit.title", ("name", creature.Name)),
            Disabled = waiting == 0 || !room,
            TooltipText = waiting == 0 ? Texts.Line("town.recruitment-window.nobody-waits") : !room ? Texts.Line("town.recruitment-window.no-room")
                : Texts.Line("town.recruitment-window.waiting", ("count", waiting)),
        };
        button.Pressed += () => RecruitControls.InTown(button, panel, town, creature);
        return button;
    }

    internal string RecruitAllHint(RecruitPlan plan) => plan.IsEmpty
        ? Texts.Line("town.bulk-recruit-unavailable")
        : panel.BulkPreview(plan.Orders.Select(o => (o.Creature, o.Count)), plan.Cost);

    /// <summary>Recruit all (ADR-296): the plan's lines and total, then <see cref="RecruitManyCommand"/>.</summary>
    internal void RecruitAll(Town town)
    {
        var state = panel.State;
        var plan = TownPlans.Recruit(state, town);
        if (plan.IsEmpty)
        {
            panel.ShowStatus(Texts.Line("town.bulk-recruit-unavailable"));
            return;
        }

        var hero = TownRules.VisitingHero(state, town);
        var body = new VBoxContainer();
        body.AddChild(new Label { Text = Texts.Key("recruit.now") });
        var rows = new GridContainer { Columns = 3 };
        rows.AddThemeConstantOverride("h_separation", UiSpacing.Section);
        body.AddChild(rows);
        foreach (var order in plan.Orders)
        {
            var offer = RecruitmentOffer.InTown(state, town, state.Creatures.Get(order.Creature));
            var into = order.Hero is null ? RecruitControls.Garrison(town) : hero!.Name;
            rows.AddChild(RecruitControls.Stack(offer.Creature, order.Count));
            rows.AddChild(new Label { Text = RecruitControls.Stock(offer), TooltipText = Texts.Key("recruit.forecast") });
            rows.AddChild(new Label { Text = Texts.Line("recruit.into", ("destination", into)) });
        }

        body.AddChild(new HSeparator());
        var total = new HBoxContainer();
        total.AddChild(new Label { Text = Texts.Key("recruit.total"), ThemeTypeVariation = UiTheme.QuietLabel });
        total.AddChild(new CostLabel(plan.Cost, panel.Treasury));
        body.AddChild(total);
        ConfirmDialog.Open(panel, Texts.Key("recruit.all"), body, Texts.Key("recruit.hire"),
            () => panel.Run(new RecruitManyCommand(panel.Player, town.Id, plan.Orders)));
    }
}
