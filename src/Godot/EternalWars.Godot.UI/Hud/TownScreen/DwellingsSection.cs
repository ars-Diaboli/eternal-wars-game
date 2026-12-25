using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The dwellings (7 of 9, every tier): per line its state, waiting creatures and growth (a warning when building it closes others), the
/// Build / Upgrade button, and recruit buttons for the base and the upgraded creature.
/// </summary>
internal sealed class DwellingsSection(ITownSectionHost panel) : TownSection(panel)
{
    public GridContainer Grid { get; } = new() { Columns = 4 };

    protected override Node Anchor => Grid;

    public override void Show(Town town)
    {
        var state = State;
        Grid.ClearChildren();
        var resources = state.CurrentPlayer.Resources;
        var choices = BuildingTree.DwellingChoices(state, town).ToDictionary(c => c.Line.Id);
        foreach (var line in TownRules.Lines(state, town))
        {
            var level = town.DwellingLevel(line.Id);
            var available = town.AvailableOf(line.Id);
            var choice = choices.GetValueOrDefault(line.Id);
            var warning = choice is { ClosedLines.Count: > 0 } ? "  ⚠ " + Texts.Line("town.dwellings.closes",
                ("dwellings", string.Join(", ", choice.ClosedLines.Select(l => Texts.Line("common.tier-and-creature", ("tier", l.Tier), ("creature", l.Name)))))) : "";
            var dwellingLine = line;
            Grid.AddChild(new Label
            {
                Text = Texts.Line(level switch { 0 => Texts.Key("town.dwellings.line-unbuilt"), 1 => Texts.Key("town.dwellings.line-built"),
                    _ => Texts.Key("town.dwellings.line-upgraded") }, ("tier", line.Tier), ("creature", line.Name), ("waiting", available),
                        ("growth", TownRules.NextWeekGrowth(state, town, line))) + warning,
                CustomMinimumSize = UiSizes.Width(UiSizes.TownLineWidth),
                Modulate = warning.Length > 0 ? UiTheme.TextCaution : Colors.White,
            }.WithInfo(detailed => InfoSheets.Dwelling(Session.State, town, dwellingLine, detailed)));

            var next = TownRules.NextDwellingLevel(state, town, line);
            var refusal = TownRules.CheckDwelling(state, town, line.Id)?.Text;
            var build = new Button
            {
                Text = next is null ? "—" : next.Level == 1 ? Texts.Key("common.build") : Texts.Key("common.upgrade"),
                Disabled = refusal is not null,
                TooltipText = Tooltip(state, town, next, refusal, choice),
            };
            if (next is not null)
            {
                build.WithCost(TownRules.BuildCost(state, town, next), treasury: resources);
            }

            build.Pressed += () => Run(new BuildDwellingCommand(state.CurrentPlayer.Id, town.Id, line.Id));
            Grid.AddChild(build);

            foreach (var creature in new[] { line, line.UpgradesTo is { } up ? state.Creatures.Get(up) : null })
            {
                var canRecruit = creature is not null && level >= (creature == line ? 1 : 2) && available > 0;
                var count = canRecruit ? TownRules.MaxAffordable(resources, TownRules.CreatureCost(state, town, creature!), available) : 0;
                var recruit = new Button
                {
                    Text = creature is null ? "—" : Texts.Line("town.dwellings.recruit", ("count", count), ("creature", creature.Name)),
                    Disabled = count == 0 || !town.Garrison.CanAccept(creature!.Id) && TownRules.VisitingHero(state, town)?.Army.CanAccept(creature.Id) != true,
                };
                if (creature is not null)
                {
                    recruit.WithCost(TownRules.CreatureCost(state, town, creature), " " + Texts.Line("town.cost-each"), resources);
                }

                if (creature is not null)
                {
                    var id = creature.Id;
                    recruit.Pressed += () => RecruitControls.InTown(Grid, Panel, town, creature);
                    recruit.WithInfo(detailed => InfoSheets.Creature(Session.State, id, detailed));
                }

                Grid.AddChild(recruit);
            }
        }
    }

    /// <summary>What a dwelling has waiting and grows, what is built, and what the player can pay for.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<DwellingBuilt>(events)
            .On<CreaturesRecruited>(events)
            .On<CreaturesRecruitedMany>(events)
            .On<TownCreaturesGrew>(events)
            .On<ResourcesChanged>(events)
            .On<ObjectOwnerChanged>(events, e => e.Kind == MapObjectKind.Dwelling);

    private static string Tooltip(GameState state, Town town, BuildingLevel? next, string? refusal, DwellingChoice? choice)
    {
        if (next is null)
        {
            return Texts.Line("town.dwellings.complete");
        }

        var lines = new List<string> { Texts.Line("town.building-tree.cost", ("cost", ResourceIcons.Describe(TownRules.BuildCost(state, town, next)))) };
        if (choice is { TiersLeftOut.Count: > 0 })
        {
            lines.Add(Texts.Line("town.dwellings.no-room-for-tier", ("tiers", string.Join(", ", choice.TiersLeftOut))));
        }

        if (choice is { ClosedLines.Count: > 0 })
        {
            lines.Add(Texts.Line("town.dwellings.closes-long",
                ("dwellings", string.Join(", ", choice.ClosedLines.Select(l => Texts.Line("common.tier-and-creature", ("tier", l.Tier), ("creature", l.Name)))))));
        }

        lines.Add(refusal ?? Texts.Line("town.building-tree.click-to-build"));
        return string.Join("\n", lines);
    }
}
