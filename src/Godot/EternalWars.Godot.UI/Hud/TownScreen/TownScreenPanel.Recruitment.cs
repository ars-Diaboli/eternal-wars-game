using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// Recruitment (ADR-296): a <see cref="CreatureCard"/> per line (unbuilt lines greyed, "build it in the Hall"), the recruit dialog with its
/// destination, and Recruit all with its summary before paying. The dwelling window shows one line's card large with its building, the
/// recruit buttons and Upgrade the dwelling.
/// </summary>
public partial class TownScreenPanel
{
    /// <summary>
    /// Recruitment's and a dwelling's events beside the whole screen's (the dwellings built, the governor's discount): who waits, the room in the
    /// garrison and the visiting hero's army, and what the owner can pay.
    /// </summary>
    private void RecruitmentEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<TownCreaturesGrew>(events, e => this.IsShown(e.Town))
            .OnArmies(events, this)
            .OnHeroPresence(events, this)
            .OnTreasury(events, this);

    /// <summary>The cells of the quick recruitment row, as an army's slots: the built lines from the left, the rest empty.</summary>
    private const int QuickCells = 7;

    /// <summary>The quick recruitment row's portraits, loaded at the army slots' size so the cells stay sharp at their largest.</summary>
    private const int QuickPortraitSize = 60;

    /// <summary>
    /// The row as large as its frame lets it be: the cells share the frame's width, square, no taller than the frame and no larger than an
    /// army slot (<see cref="ArmyBar.SlotSize"/>), at the frame's bottom.
    /// </summary>
    private void FitQuickRecruit()
    {
        var count = _quickRecruit.GetChildCount();
        if (count == 0)
        {
            return;
        }

        var frame = _quickRecruitFrame.Size;
        var side = Mathf.Clamp(Mathf.Min(Mathf.Floor((frame.X - ((count - 1) * UiSpacing.Cell)) / count), frame.Y), 16, ArmyBar.SlotSize.Y);
        foreach (var slot in _quickRecruit.GetChildren().OfType<Control>())
        {
            slot.CustomMinimumSize = new Vector2(side, side);
        }

        _quickRecruit.Size = Vector2.Zero; // shrinks to the cells
        _quickRecruit.Position = new Vector2(0, frame.Y - side);
    }

    /// <summary>
    /// The bottom bar's quick recruitment row, as an army row of <see cref="QuickCells"/> cells: a built line's creature (the upgraded one once
    /// the dwelling is) with how many wait, a click opening its dwelling window to recruit them; the cells after the built lines empty. Then
    /// whether Recruit all has anything to recruit.
    /// </summary>
    private void ShowQuickRecruit(Town town)
    {
        var state = State;
        _quickRecruit.ClearChildren();
        _quickRecruit.AddThemeConstantOverride("separation", UiSpacing.Cell);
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
            slot.AddChild(SlotOverlay.Place(count, LayoutPreset.BottomRight));
            var dwelling = line;
            slot.WithInfo(detailed => InfoSheets.Dwelling(_session.State, town, dwelling, detailed));
            slot.Pressed += () => ShowDwelling(dwelling.Id);
            _quickRecruit.AddChild(slot);
        }

        for (var empty = built.Count; empty < QuickCells; empty++)
        {
            var slot = new Button { ThemeTypeVariation = UiTheme.SlotButton, Disabled = true, FocusMode = FocusModeEnum.None };
            slot.SetMeta(AutoInput.LabelMeta, "—");
            _quickRecruit.AddChild(slot);
        }

        FitQuickRecruit();
        var plan = TownPlans.Recruit(state, town);
        _recruitAll.Disabled = plan.IsEmpty;
        _recruitAll.TooltipText = plan.IsEmpty
            ? "Nothing waits that you can pay for and find room for."
            : $"The most of every line, top tier first: {ResourceIcons.Describe(plan.Cost)}";
    }

    private void FillRecruitment(Town town, VBoxContainer body)
    {
        var state = State;
        var top = new HBoxContainer();
        var plan = TownPlans.Recruit(state, town);
        var all = new Button
        {
            Text = "Recruit all",
            Disabled = plan.IsEmpty,
            TooltipText = plan.IsEmpty ? "Nothing waits that you can pay for and find room for." : $"The most of every line, top tier first: {ResourceIcons.Describe(plan.Cost)}",
        };
        all.Pressed += () => RecruitAll(town);
        top.AddChild(all);
        top.AddChild(ResourceIcons.Balance(Treasury.Gold));
        body.AddChild(top);

        var flow = new HFlowContainer();
        body.AddChild(flow);
        foreach (var line in TownRules.Lines(state, town))
        {
            var column = new VBoxContainer();
            var card = new CreatureCard(state, line, town, Treasury);
            var level = town.DwellingLevel(line.Id);
            column.AddChild(card);
            if (level == 0)
            {
                card.Modulate = UiTheme.DimmedInactive;
                column.AddChild(Note("Not built: build it in the Hall."));
            }
            else
            {
                column.AddChild(RecruitButton(town, line, () => card.Upgraded && level >= 2 ? card.Shown : line, $"Recruit {line.Name}"));
            }

            flow.AddChild(column);
        }
    }

    /// <summary>The dwelling window: the line's card, its building, recruiting base or upgraded, and the dwelling's next level.</summary>
    private void FillDwelling(Town town, VBoxContainer body)
    {
        var state = State;
        if (_dwelling is not { } id || TownRules.Lines(state, town).FirstOrDefault(l => l.Id == id) is not { } line)
        {
            body.AddChild(Note("This town has no such dwelling."));
            return;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        var card = new CreatureCard(state, line, town, Treasury) { CustomMinimumSize = new Vector2(CreatureCard.Width + 80, 0) };
        row.AddChild(card);
        var side = new VBoxContainer();
        var level = town.DwellingLevel(line.Id);
        var status = BuildingTree.DwellingStatus(state, town, line);
        var next = TownRules.NextDwellingLevel(state, town, line);
        var refusal = TownRules.CheckDwelling(state, town, line.Id);
        var tile = new BuildingTile($"{line.Name} dwelling", next is null ? level : level + 1, line.UpgradesTo is null ? 1 : 2, status,
            next is null ? null : TownRules.BuildCost(state, town, next), Treasury, TileTooltip(status, refusal));
        tile.WithInfo(detailed => InfoSheets.Dwelling(_session.State, town, line, detailed));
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
            }.WithCost(TownRules.BuildCost(state, town, next), treasury: Treasury);
            build.Pressed += () => Run(new BuildDwellingCommand(Player, town.Id, line.Id));
            side.AddChild(build);
        }

        row.AddChild(side);
        body.AddChild(row);
    }

    /// <summary>A line's Recruit button: greyed while nothing waits; it opens the recruit dialog for the creature <paramref name="creature"/> gives.</summary>
    private Button RecruitButton(Town town, CreatureDefinition line, Func<CreatureDefinition> creature, string text)
    {
        var waiting = town.AvailableOf(line.Id);
        var hero = TownRules.VisitingHero(State, town);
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
        var state = State;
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
            $"Recruit {creature.Name}", 1, available, Math.Max(1, TownRules.MaxAffordable(Treasury, cost, available)), "Recruit", cost, Treasury, n => $"{n} of {available}")
        {
            ChoiceCaption = "Into",
            Choices =
            [
                new SliderChoice("Garrison", garrisonFits, garrisonFits ? "" : "The garrison has no room for them."),
                new SliderChoice(hero is null ? "Visiting hero" : hero.Name, heroFits, hero is null ? "No hero is visiting." : heroFits ? "" : $"{hero.Name} has no room for them."),
            ],
            Choice = garrisonFits || !heroFits ? 0 : 1,
        };
        SliderDialog.Open(this, request, (count, into) =>
            Run(new RecruitCommand(Player, town.Id, creature.Id, count, into == 1 ? hero?.Id : null)));
    }

    /// <summary>Recruit all (ADR-296): the plan's lines and total, then <see cref="RecruitManyCommand"/>.</summary>
    private void RecruitAll(Town town)
    {
        var state = State;
        var plan = TownPlans.Recruit(state, town);
        if (plan.IsEmpty)
        {
            _status.Text = "Nothing waits that you can pay for and find room for.";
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
        total.AddChild(new CostLabel(plan.Cost, Treasury));
        body.AddChild(total);
        ConfirmDialog.Open(this, "Recruit all", body, "Recruit", () => Run(new RecruitManyCommand(Player, town.Id, plan.Orders)));
    }
}
