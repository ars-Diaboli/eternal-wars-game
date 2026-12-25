using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>
/// Builds a town building, or a line's dwelling, up to its level (EVT-4 a): no cost, no day's build, and every requirement built first. A
/// dwelling of a line the 7-of-9 rule (ADR-030) has closed is skipped, so a town never holds more than seven lines; a second Capitol of the
/// owner is built (ADR-547).
/// </summary>
internal sealed class BuildHandler : MapEventActionHandler<BuildAction>
{
    protected override bool Apply(MapEventActionContext context, BuildAction action)
    {
        if (context.Town is { } town)
        {
            Build(context, town, action.Building, action.Level);
        }

        return true;
    }

    private static void Build(MapEventActionContext context, Town town, string building, int level, int depth = 0)
    {
        if (depth > 32)
        {
            return;
        }

        var state = context.State;
        var catalog = TownRules.Buildings(state, town);
        if (TownRules.LineOf(state, town, building) is { } line && line.Id == building)
        {
            if (!MayRaise(state, town, line))
            {
                return;
            }

            var dwelling = BuiltInBuildings.Dwelling(line.Tier);
            var top = Math.Min(level, line.UpgradesTo is null ? 1 : catalog.MaxLevel(dwelling));
            for (var l = town.DwellingLevel(line.Id) + 1; l <= top; l++)
            {
                if (!BuildRequirements(context, town, catalog.Get(dwelling, l), depth))
                {
                    return;
                }

                context.RaiseDwelling(town, line, l);
            }

            return;
        }

        if (BuiltInBuildings.DwellingTier(building) is { } tier)
        {
            // A requirement on a tier ("dwelling-3"): the town's best built line of that tier, else its first line the 7-of-9 rule leaves open.
            if (TownRules.Lines(state, town).Where(l => l.Tier == tier && MayRaise(state, town, l))
                    .OrderByDescending(l => town.DwellingLevel(l.Id)).ThenBy(l => l.Id).FirstOrDefault() is { } first)
            {
                Build(context, town, first.Id.Value, level, depth + 1);
            }

            return;
        }

        if (!catalog.Contains(building))
        {
            return;
        }

        for (var l = town.Level(building) + 1; l <= Math.Min(level, catalog.MaxLevel(building)); l++)
        {
            if (!BuildRequirements(context, town, catalog.Get(building, l), depth))
            {
                return;
            }

            context.Raise(town, building, l);
        }
    }

    /// <summary>Whether the line's dwelling stands or the 7-of-9 rule (ADR-030) leaves room for it (ADR-547).</summary>
    private static bool MayRaise(GameState state, Town town, Creatures.CreatureDefinition line) =>
        town.DwellingLevel(line.Id) > 0 || TownRules.CheckDwellingChoice(state, town, line.Id, 1) is null;

    private static bool BuildRequirements(MapEventActionContext context, Town town, BuildingLevel level, int depth)
    {
        foreach (var requirement in level.Requires.Where(r => TownRules.Level(context.State, town, r.Building) < r.Level))
        {
            Build(context, town, requirement.Building.Value, requirement.Level, depth + 1);
            if (TownRules.Level(context.State, town, requirement.Building) < requirement.Level)
            {
                return false;
            }
        }

        return true;
    }

    protected override string Line(BuildAction action, GameState? state) => action.Level > 1
        ? Texts.Line("event.do.build-to", ("building", action.Building), ("level", action.Level))
        : Texts.Line("event.do.build", ("building", action.Building));

    protected override EventWorth Worth(IMapEventValuer valuer, BuildAction action) =>
        valuer.Town is { } town && town.Level(action.Building) < action.Level ? EventWorth.Gain(1000) : EventWorth.Nothing;
}
