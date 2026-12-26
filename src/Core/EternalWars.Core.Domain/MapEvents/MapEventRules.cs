using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>A problem with the map events: what is wrong, the event it is in and where on the map, when known.</summary>
public sealed record MapEventProblem(string Message, string? Event = null, Common.MapPosition? Position = null);

/// <summary>
/// What makes a map's events and quest objects unusable (ADR-115): checked when a map is loaded, and shown as errors by the editor's validator,
/// which adds its warnings (<see cref="MapEventChecks"/>).
/// </summary>
public static class MapEventRules
{
    /// <summary>The events' errors against the map they belong to; empty when they can run.</summary>
    public static IReadOnlyList<string> Problems(GameState state, MapEventSet set) => [.. Check(state, set).Select(p => p.Message)];

    /// <summary>The events' errors with the event and the place they concern.</summary>
    public static IReadOnlyList<MapEventProblem> Check(GameState state, MapEventSet set)
    {
        var problems = new List<MapEventProblem>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in set.Events)
        {
            if (string.IsNullOrWhiteSpace(definition.Name) || !names.Add(definition.Name))
            {
                problems.Add(new(Texts.Line("event.check.own-name", ("event", definition.Name)), definition.Name));
            }

            if (definition.Kind is not (MapEventKind.Town or MapEventKind.Captured) && definition.Towns.Count > 0)
            {
                problems.Add(new(Texts.Line("event.check.names-towns", ("event", definition.Name)), definition.Name));
            }

            foreach (var town in definition.Towns.Where(t => state.FindObject(new Common.MapObjectId(t)) is not Town))
            {
                problems.Add(new(Texts.Line("event.check.names-no-town", ("event", definition.Name), ("object", town)), definition.Name));
            }

            problems.AddRange(Check(state, set, definition).Select(p => new MapEventProblem(Texts.Line("event.check.of", ("event", definition.Name),
                ("problem", p)), definition.Name)));
        }

        var quests = new HashSet<string>(StringComparer.Ordinal);
        foreach (var site in state.ObjectsById<QuestSite>().Where(s => s.Quest is not null))
        {
            var at = Texts.Line("event.check.site", ("site", EnumNames.InSentence(site.Definition.Name)), ("id", site.Id.Value));
            if (set.Find(site.Quest!) is not { Kind: MapEventKind.Quest } quest)
            {
                problems.Add(new(Texts.Line("event.check.site-no-quest", ("site", at), ("quest", site.Quest)), null, site.Position));
                continue;
            }

            if (!quests.Add(quest.Name))
            {
                problems.Add(new(Texts.Line("event.check.site-shares", ("site", at), ("quest", quest.Name)), quest.Name, site.Position));
            }

            if (site.Kind == MapObjectKind.QuestGate && (quest.Stages.Count != 1 || quest.Stages[0].Actions.Count > 0))
            {
                problems.Add(new(Texts.Line("event.check.gate-stages", ("site", at)), quest.Name, site.Position));
            }
        }

        foreach (var box in state.ObjectsById<PandorasBox>().Where(b => b.Event is not null))
        {
            if (set.Find(box.Event!) is not { Kind: MapEventKind.Hero })
            {
                problems.Add(new(Texts.Line("event.check.box-event", ("box", box.Id.Value), ("event", box.Event)), null, box.Position));
            }
        }

        var cells = new HashSet<Common.MapPosition>();
        foreach (var cell in set.Cells)
        {
            var at = Texts.Line("event.check.cell", ("at", cell.Position));
            if (set.Find(cell.Event) is not { Kind: MapEventKind.Hero })
            {
                problems.Add(new(Texts.Line("event.check.cell-event", ("cell", at), ("event", cell.Event)), null, cell.Position));
            }

            if (!cells.Add(cell.Position))
            {
                problems.Add(new(Texts.Line("event.check.cell-twice", ("cell", at)), cell.Event, cell.Position));
            }

            if (!state.Map.Contains(cell.Position) || !state.Terrains.IsPassable(state.Map.GetTerrain(cell.Position)) || state.ObjectCellAt(cell.Position) is not null)
            {
                problems.Add(new(Texts.Line("event.check.cell-blocked", ("cell", at)), cell.Event, cell.Position));
            }
        }

        foreach (var name in set.KeptVariables.Concat(set.TakenVariables).Where(v => !set.Variables.ContainsKey(v)).Distinct(StringComparer.Ordinal))
        {
            problems.Add(new(Texts.Line("event.check.campaign-variable", ("variable", name))));
        }

        return problems;
    }

    private static IEnumerable<string> Check(GameState state, MapEventSet set, MapEventDefinition definition)
    {
        if (definition.Kind == MapEventKind.Quest)
        {
            if (definition.Actions.Count > 0 || definition.Stages.Count == 0)
            {
                yield return Texts.Line("event.check.quest-stages");
            }

            if (definition.Stages.Any(s => string.IsNullOrWhiteSpace(s.Proposal)))
            {
                yield return Texts.Line("event.check.quest-proposal");
            }

            if (definition.Stages.SelectMany(MapEventTree.RequirementExpressions).OfType<RandomExpr>().Any())
            {
                yield return Texts.Line("event.check.quest-random");
            }
        }
        else if (definition.Stages.Count > 0)
        {
            yield return Texts.Line("event.check.stages-elsewhere");
        }

        foreach (var name in MapEventTree.Expressions(definition).OfType<VariableExpr>().Select(v => v.Name)
                     .Concat(MapEventTree.Actions(definition).OfType<SetVariableAction>().Select(a => a.Variable))
                     .Where(n => !set.Variables.ContainsKey(n)).Distinct())
        {
            yield return Texts.Line("event.check.variable", ("variable", name));
        }

        foreach (var random in MapEventTree.Expressions(definition).OfType<RandomExpr>().Where(r => r.Min > r.Max))
        {
            yield return Texts.Line("event.check.random-range", ("min", random.Min), ("max", random.Max));
        }

        foreach (var action in MapEventTree.Actions(definition))
        {
            if (Problem(state, set, definition, action) is { } problem)
            {
                yield return problem;
            }
        }
    }

    private static string? Problem(GameState state, MapEventSet set, MapEventDefinition definition, EventAction action) => action switch
    {
        QuestionAction { Answers.Count: < 2 or > 3 } => Texts.Line("event.check.answers"),
        EnableEventAction { Event: { } other } when set.Find(other) is null => Texts.Line("event.check.no-event", ("event", other)),
        RunEventAction run when set.Find(run.Event) is null => Texts.Line("event.check.no-event", ("event", run.Event)),
        RunEventAction run when set.Find(run.Event) is { Kind: MapEventKind.Quest } => Texts.Line("event.check.runs-quest", ("event", run.Event)),
        RemoveCellAction when definition.Kind != MapEventKind.Hero => Texts.Line("event.check.no-cell"),
        SkillAction skill when !BuiltInSkills.Contains(skill.Skill) => Texts.Line("event.check.unknown-skill", ("skill", skill.Skill)),
        SkillAction { Level: SkillLevel.None } => Texts.Line("event.check.skill-level"),
        ArtifactAction artifact when !state.Artifacts.TryGet(artifact.Artifact, out _) => Texts.Line("event.check.unknown-artifact",
            ("artifact", artifact.Artifact)),
        SpellAction spell when !state.Spells.Contains(spell.Spell) => Texts.Line("event.check.unknown-spell", ("spell", spell.Spell)),
        CreaturesAction creatures when !state.Creatures.Contains(creatures.Creature) => Texts.Line("event.check.unknown-creature", ("creature", creatures.Creature)),
        AvailableCreaturesAction available when !state.Creatures.Contains(available.Line) => Texts.Line("event.check.unknown-creature",
            ("creature", available.Line)),
        GiveHeroAction give when !state.HeroRoster.Contains(give.Hero) => Texts.Line("event.check.unknown-hero", ("hero", give.Hero)),
        MoraleAction morale when Math.Abs(morale.Morale) > MapEventService.MaxMoraleOrLuck || Math.Abs(morale.Luck) > MapEventService.MaxMoraleOrLuck =>
            Texts.Line("event.check.morale", ("most", MapEventService.MaxMoraleOrLuck)),
        BattleAction battle when battle.Army.Count is < 1 or > Army.SlotCount || battle.Army.Any(s => s.Count < 1 || !state.Creatures.Contains(s.Creature)) =>
            Texts.Line("event.check.battle-army", ("slots", Army.SlotCount)),
        BattleAction when definition.Kind is not (MapEventKind.Hero or MapEventKind.Quest) => Texts.Line("event.check.battle-kind"),
        _ => null,
    };
}
