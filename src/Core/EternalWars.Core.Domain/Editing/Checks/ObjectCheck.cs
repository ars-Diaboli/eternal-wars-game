using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// The map objects: a passable entrance, then each kind's problems, every one of them (owners, gate links, known creatures, artifacts and heroes, prisons, garrisons,
/// towns, Pandora's Boxes, quest objects without a quest). Where the answer is clear an issue carries its fix (ADR-265): a gate is linked with
/// the only gate it can pair with, and what belongs to a missing player becomes neutral. Every kind that has an owner (a town, a mine, a map
/// dwelling, a resource provider, a map garrison) is checked alike: an owner that is not a player of the map is an error; neutral is fine.
/// </summary>
internal sealed class ObjectCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Objects;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        foreach (var mapObject in scenario.Objects)
        {
            if (mapObject.Definition.Footprint.HasVisit && !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(mapObject.VisitPosition)))
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.object.impassable-entrance", ("object", mapObject.Definition.Name)),
                    mapObject.VisitPosition);
            }

            var name = mapObject.Definition.Name;
            if (mapObject is IFlaggable { Owner: { } owner } && !scenario.HasPlayer(owner))
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.object.no-player", ("object", (mapObject as Town)?.Name ?? name)), mapObject.Position)
                {
                    Fix = Neutral(mapObject, owner),
                };
            }

            switch (mapObject)
            {
                case Mine mine:
                    if (mine.Guard is { } guard && !scenario.Creatures.Contains(guard.Creature))
                    {
                        yield return new(IssueSeverity.Error, Texts.Line("check.object.guard-unknown-creature", ("object", name),
                            ("creature", guard.Creature)), mine.Position);
                    }

                    break;
                case TwoWayGate { LinkedGate: null } gate:
                    yield return new(IssueSeverity.Warning, Texts.Line("check.object.not-linked", ("object", name)),
                        gate.Position) { Fix = PairFor(scenario, gate) };
                    break;
                case TwoWayGate { LinkedGate: { } link } gate
                    when scenario.FindObject(link) is not TwoWayGate partner || partner.LinkedGate != gate.Id:
                    yield return new(IssueSeverity.Error, Texts.Line("check.object.link-not-mutual", ("object", name)), gate.Position)
                    {
                        // The gate it points at, of its kind, is linked to nothing and pointed at by it alone: linking that one back is the clear answer.
                        Fix = scenario.FindObject(link) is TwoWayGate { LinkedGate: null } back && back.Definition.Id == gate.Definition.Id
                            && scenario.ObjectsOf<TwoWayGate>().Count(g => g.LinkedGate == back.Id) == 1
                            ? new LinkGatesFix(Texts.Line("check.fix.link-back", ("object", EnumNames.InSentence(back.Definition.Name)),
                                ("place", At(back.Position))), gate.Id, back.Id)
                            : null,
                    };
                    break;
                case OneWayGateEntrance { Exit: null } entrance:
                    yield return new(IssueSeverity.Warning, Texts.Line("check.object.no-exit", ("object", name)), entrance.Position) { Fix = ExitFor(scenario) };
                    break;
                case OneWayGateEntrance { Exit: { } exit } entrance
                    when scenario.FindObject(exit) is not OneWayGateExit:
                    yield return new(IssueSeverity.Error, Texts.Line("check.object.points-at-no-exit", ("object", name)), entrance.Position);
                    break;
                case OneWayGateExit exit when !scenario.ObjectsOf<OneWayGateEntrance>().Any(e => e.Exit == exit.Id):
                    yield return new(IssueSeverity.Warning, Texts.Line("check.object.unused-exit", ("object", name)), exit.Position) { Fix = ExitFor(scenario) };
                    break;
                case ArtifactPickup { Artifact: { } artifact } pickup when !scenario.Artifacts.Contains(artifact):
                    yield return new(IssueSeverity.Error, Texts.Line("check.object.unknown-artifact", ("object", name), ("artifact", artifact)), pickup.Position);
                    break;
                case CreatureDwelling dwelling when !scenario.Creatures.Contains(dwelling.Creature):
                    yield return new(IssueSeverity.Error, Texts.Line("check.object.unknown-creature", ("object", name),
                        ("creature", dwelling.Creature)), dwelling.Position);
                    break;
                case CreatureDwelling dwelling when scenario.Creatures.IsUpgrade(dwelling.Creature):
                    yield return new(IssueSeverity.Error,
                        Texts.Line("check.object.sells-upgraded", ("object", name), ("creature", dwelling.Creature),
                            ("base", scenario.Creatures.BaseOf(dwelling.Creature))),
                        dwelling.Position);
                    break;
                case MonsterGuard monster when !scenario.Creatures.Contains(monster.Creature):
                    yield return new(IssueSeverity.Error, Texts.Line("check.object.monster-unknown-creature", ("creature", monster.Creature)), monster.Position);
                    break;
                case Prison prison:
                    if (prison.Hero is { } prisoner && !scenario.HeroRoster.Contains(prisoner))
                    {
                        yield return new(IssueSeverity.Error, Texts.Line("check.object.unknown-hero", ("object", name), ("hero", prisoner)), prison.Position);
                    }
                    else if (scenario.Heroes.Any(h => h.Definition is { } d && d == prison.Hero))
                    {
                        yield return new(IssueSeverity.Warning, Texts.Line("check.object.hero-on-map", ("object", name)), prison.Position);
                    }

                    if (!scenario.Terrains.IsPassable(scenario.Map.GetTerrain(prison.Position)))
                    {
                        yield return new(IssueSeverity.Error, Texts.Line("check.object.freed-hero-ground", ("object", name)), prison.Position);
                    }

                    break;
                case MapGarrison garrison:
                    if (garrison.Troops.Stacks.Any(s => !scenario.Creatures.Contains(s.Stack.Creature)))
                    {
                        yield return new(IssueSeverity.Error, Texts.Line("check.object.unknown-garrison", ("object", name)), garrison.Position);
                    }
                    else if (garrison is { Owner: null, Troops.IsEmpty: true })
                    {
                        yield return new(IssueSeverity.Warning, Texts.Line("check.object.empty-garrison", ("object", name)), garrison.Position);
                    }

                    break;
                case Town town:
                    foreach (var problem in TownProblems(scenario, town))
                    {
                        yield return new(IssueSeverity.Error, problem, town.Position);
                    }

                    break;
                case PandorasBox box:
                    foreach (var problem in BoxProblems(scenario, box))
                    {
                        yield return new(IssueSeverity.Error, problem, box.Position);
                    }

                    break;
                case QuestSite { Quest: null } site:
                    yield return new(IssueSeverity.Warning, site.IsBarrier ? Texts.Line("check.object.barrier-without-quest", ("object", name))
                        : Texts.Line("check.object.no-quest", ("object", name)), site.Position);
                    break;
            }
        }
    }

    /// <summary>The fix of a thing whose owner is not a player of the map: it becomes neutral.</summary>
    private static OwnerFix Neutral(MapObject mapObject, PlayerId missing) =>
        new(Texts.Line("check.fix.neutral", ("object", EnumNames.InSentence(mapObject.Definition.Name))), mapObject.Id, missing, null);

    /// <summary>
    /// The gate an unlinked two-way gate clearly pairs with, among the gates of its kind (a subterranean gate pairs with a subterranean gate):
    /// the one gate that points at it, else the one other unlinked gate when no gate points at either; null when there is no such gate or more
    /// than one.
    /// </summary>
    private static LinkGatesFix? PairFor(GameState scenario, TwoWayGate gate)
    {
        var gates = scenario.ObjectsOf<TwoWayGate>().Where(g => g.Definition.Id == gate.Definition.Id).ToList();
        if (scenario.ObjectsOf<TwoWayGate>().Any(g => g.LinkedGate == gate.Id && g.Definition.Id != gate.Definition.Id))
        {
            return null; // a gate of another kind points at it: not clear
        }

        var pointing = gates.Where(g => g.LinkedGate == gate.Id).ToList();
        var partner = pointing.Count switch
        {
            1 => pointing[0],
            0 => gates.Where(g => g.LinkedGate is null && !gates.Any(o => o.LinkedGate == g.Id)).ToList() is [var a, var b] && (a == gate || b == gate)
                ? (a == gate ? b : a)
                : null,
            _ => null,
        };
        return partner is null ? null : new LinkGatesFix(Texts.Line("check.fix.link-with", ("object", EnumNames.InSentence(partner.Definition.Name)),
            ("place", At(partner.Position))), gate.Id, partner.Id);
    }

    /// <summary>The fix of a one-way entrance without an exit and an exit no entrance uses, when the map has exactly one of each: link them.</summary>
    private static GateExitFix? ExitFor(GameState scenario)
    {
        var exits = scenario.ObjectsOf<OneWayGateExit>();
        var entrances = scenario.ObjectsOf<OneWayGateEntrance>();
        return entrances.Where(e => e.Exit is null).ToList() is [var entrance] && exits.Where(x => !entrances.Any(e => e.Exit == x.Id)).ToList() is [var exit]
            ? new GateExitFix(Texts.Line("check.fix.exit", ("entrance", At(entrance.Position)), ("exit", At(exit.Position))), entrance.Id, exit.Id)
            : null;
    }

    /// <summary>A tile as the fixes name it: x, y, and "underground" below the surface.</summary>
    internal static string At(MapPosition position) => position.Level > 0
        ? Texts.Line("editor.place.underground", ("x", position.X), ("y", position.Y))
        : Texts.Line("editor.place.tile", ("x", position.X), ("y", position.Y));

    /// <summary>A Pandora's Box (ADR-100): it must hold something (or run a hero event), only gains, and only what exists.</summary>
    private static IEnumerable<string> BoxProblems(GameState scenario, PandorasBox box)
    {
        if (box.Contents.IsEmpty && box.Event is null)
        {
            yield return Texts.Line("check.box.empty", ("object", box.Definition.Name));
        }

        // An event that is not a hero event is reported with the map events.
        if (box.Contents.Problem() is { } problem)
        {
            yield return problem.Text;
        }

        foreach (var artifact in box.Contents.Artifacts.Where(a => !scenario.Artifacts.Contains(a)))
        {
            yield return Texts.Line("check.object.unknown-artifact", ("object", box.Definition.Name), ("artifact", artifact));
        }

        foreach (var stack in box.Contents.Creatures.Concat(box.Guard).Where(s => !scenario.Creatures.Contains(s.Creature)))
        {
            yield return Texts.Line("check.box.unknown-creature", ("object", box.Definition.Name), ("creature", stack.Creature));
        }
    }

    /// <summary>A town's problems (its owner is checked with every owned object's): buildings and their requirements, one Capitol, its dwellings, garrison and guild spells.</summary>
    private static IEnumerable<string> TownProblems(GameState scenario, Town town)
    {
        foreach (var (building, level) in town.Buildings.Where(b => b.Value > TownRules.Buildings(scenario, town).MaxLevel(b.Key)))
        {
            yield return Texts.Line("check.town.building-level", ("town", town.Name), ("building", building), ("level", level));
        }

        if (TownRules.UnmetRequirement(scenario, town) is { } requirement)
        {
            yield return Texts.Line("check.town.building-requirement", ("town", town.Name), ("requirement", requirement));
        }

        if (town.Owner is { } capitolOwner && town.Level(BuiltInBuildings.TownHall) >= BuiltInBuildings.CapitolLevel
            && TownRules.CapitolOf(scenario, capitolOwner, except: town) is { } first && first.Id.Value < town.Id.Value)
        {
            yield return Texts.Line("check.town.second-capitol", ("town", town.Name), ("first", first.Name));
        }

        var lines = TownRules.Lines(scenario, town);
        foreach (var (line, level) in town.Dwellings)
        {
            if (lines.FirstOrDefault(l => l.Id == line) is not { } definition)
            {
                yield return Texts.Line("check.town.unknown-line", ("town", town.Name), ("line", line));
            }
            else if (level > 1 && definition.UpgradesTo is null)
            {
                yield return Texts.Line("check.town.no-upgrade", ("town", town.Name), ("creature", definition.Name));
            }
        }

        if (town.Dwellings.Count > 0 && town.Dwellings.Keys.First() is var any && TownRules.CheckDwellingChoice(scenario, town, any, town.DwellingLevel(any)) is { } choice)
        {
            yield return Texts.Line("check.town.dwelling-rule", ("town", town.Name), ("problem", choice));
        }

        foreach (var (_, stack) in town.Garrison.Stacks.Where(s => !scenario.Creatures.Contains(s.Stack.Creature)))
        {
            yield return Texts.Line("check.town.garrison-unknown-creature", ("town", town.Name), ("creature", stack.Creature));
        }

        if (Magic.MagicRules.GuildSpellsProblem(scenario.Spells, town.TownType, town.FixedGuildSpells) is { } spells)
        {
            yield return Texts.Line("check.town.guild-spells", ("town", town.Name), ("problem", spells));
        }
    }
}
