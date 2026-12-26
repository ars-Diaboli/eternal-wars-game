using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Info;

public static partial class InfoSheets
{

    /// <summary>
    /// What a right click on a map cell shows <paramref name="viewer"/> (ADR-154): a hero it sees there, else the object covering the cell (live
    /// while in sight, as last seen under the fog), else the ground. Null for a cell the player has not explored.
    /// </summary>
    public static InfoSheet? MapCell(GameState state, PlayerId viewer, MapPosition cell, bool detailed) => Pointed(state, viewer, cell) switch
    {
        null => null,
        { Hero: { } hero } => Hero(state, hero, viewer, detailed),
        { Live: { } live } => MapObject(state, viewer, live, detailed),
        { Remembered: { } known } => Remembered(state, known, detailed),
        _ => Ground(state, cell),
    };

    /// <summary>
    /// What <paramref name="viewer"/> may know is at <paramref name="cell"/>, for the information window and the map's descriptions alike: a
    /// hero it sees there, else the object covering the cell (live while in sight, as remembered under the fog), else the ground (all
    /// null). Null for a cell the player has not explored.
    /// </summary>
    internal static PointedAt? Pointed(GameState state, PlayerId viewer, MapPosition cell)
    {
        if (!state.Map.Contains(cell) || !state.Fog.IsExplored(viewer, cell))
        {
            return null;
        }

        if (state.HeroAt(cell) is { } hero && state.CanSee(viewer, hero))
        {
            return new PointedAt(hero, null, null);
        }

        if (state.Memory.At(viewer, cell) is { } known)
        {
            var inSight = known.Cells().Any(c => state.Fog.IsInSight(viewer, c));
            return inSight && state.FindObject(known.Id) is { } live ? new PointedAt(null, live, null) : new PointedAt(null, null, known);
        }

        return new PointedAt(null, null, null);
    }

    /// <summary>What a map cell shows a player: at most one of a hero, a live object or a remembered one; none is the ground.</summary>
    internal sealed record PointedAt(Heroes.Hero? Hero, MapObject? Live, KnownObject? Remembered);

    /// <summary>
    /// A map object the player sees now; <paramref name="visiting"/>: a hero visits it, so the line that asks for a visit to see more is left out.
    /// </summary>
    public static InfoSheet MapObject(GameState state, PlayerId viewer, MapObject mapObject, bool detailed, bool visiting = false)
    {
        var definition = mapObject.Definition;
        var lines = new List<InfoLine>();
        var owner = (mapObject as IFlaggable)?.Owner;
        if (mapObject is IFlaggable)
        {
            lines.Add(OwnerLine(state, viewer, owner));
        }

        switch (mapObject)
        {
            case Town town:
                return Town(state, viewer, town, detailed);
            case MonsterGuard monster:
                var shown = AdventureIntel.ScoutMonster(state, monster, viewer);
                var stack = (shown.Stacks is [var first, ..] ? first : null);
                if (stack is not null)
                {
                    var sheet = Creature(state, stack.Creature, detailed, stack);
                    InfoLine disposition = Texts.Line(monster.NeverFlees ? Texts.Key("info.disposition-never-flees") : Texts.Key("info.disposition"),
                        ("disposition", monster.Disposition.Name()));
                    return sheet with { Kind = Texts.Line("info.neutral-stack"), Lines = [.. sheet.Lines.Take(1), disposition, .. sheet.Lines.Skip(1)] };
                }

                break;
            case Mine mine:
                lines.Add(Texts.Line("info.mine", ("amount", mine.DailyYield), ("resource", mine.Resource.NameInSentence())));
                AddGuard(state, viewer, mine.Guard, mine.Position, lines);
                break;
            case CreatureDwelling dwelling:
                var creature = state.Creatures.Get(dwelling.Creature);
                lines.Add(Texts.Line(owner == viewer ? Texts.Key("info.own-dwelling") : Texts.Key("info.dwelling"),
                    ("creature", creature.Name), ("tier", creature.Tier), ("cost", Cost(creature.Cost)), ("waiting", dwelling.Available ?? 0)));
                AddGuard(state, viewer, dwelling.Guard, dwelling.Position, lines);
                break;
            case ArtifactPickup pickup:
                lines.Add(pickup.Artifact is { } artifact && state.Artifacts.TryGet(artifact, out var a)
                    ? Texts.Line("info.artifact-here", ("artifact", a.Name), ("tier", a.Tier.Name()), ("slot", a.Slot.Name()))
                    : Texts.Line("info.artifact-of-tier", ("tier", pickup.Tier.NameInSentence())));
                break;
            case ResourcePile pile when definition.Resource is { } resource:
                lines.Add(Texts.Line("info.resource-pile", ("resource", resource.NameInSentence())));
                break;
            case ResourceProvider:
                lines.Add(Texts.Line("info.this-week", ("income", ResourceProviderRules.DescribeWeek(definition, state.Date))));
                break;
        }

        // An arena map's day of preparation shows what some objects hold (ARN-2 c).
        lines.AddRange(AdventureIntel.ArenaContents(state, mapObject)
            .Select(line => (InfoLine)(char.ToUpperInvariant(line[0]) + line[1..] + (line.EndsWith('.') ? "" : "."))));
        AddVisits(state, viewer, mapObject, lines);
        if (detailed)
        {
            lines.Add(InfoLine.Of(Id(definition.Id), Texts.Line("info.visits", ("scope", definition.VisitScope.Name())),
                Texts.Line("info.footprint", ("width", mapObject.Footprint.Width), ("height", mapObject.Footprint.Height))));
        }

        if (lines.Count == 0 && !(visiting && definition.Footprint.HasVisit))
        {
            lines.Add(definition.Footprint.HasVisit ? Texts.Line("info.visit-to-see") : Texts.Line("info.scenery"));
        }

        return new InfoSheet(definition.Name, definition.Kind.Name(), lines);
    }

    /// <summary>A town: its owner, type and garrison as the player's Scouting shows it (ADR-125); its own town's buildings in full.</summary>
    public static InfoSheet Town(GameState state, PlayerId viewer, Town town, bool detailed)
    {
        var intel = AdventureIntel.ScoutTown(state, town, viewer);
        var lines = new List<InfoLine>
        {
            OwnerLine(state, viewer, town.Owner),
            Texts.Line("info.garrison", ("army", ShownArmyText(state, intel.Garrison))),
        };
        if (intel.GarrisonHero is { } inside)
        {
            lines.Add(Texts.Line("info.hero-in-garrison", ("hero", inside.Name), ("army", ShownArmyText(state, inside.Stacks))));
        }

        if (intel.VisitingHero is { } visitor)
        {
            lines.Add(Texts.Line("info.hero-at-gate", ("hero", visitor.Name), ("army", ShownArmyText(state, visitor.Stacks))));
        }

        if (town.Owner == viewer)
        {
            var catalog = TownRules.Buildings(state, town);
            var built = town.Buildings.Where(b => b.Value > 0 && catalog.Contains(b.Key)).Select(b => Texts.Shown(catalog.Get(b.Key, b.Value).Name)).ToList();
            lines.Add(Texts.Line("info.buildings", ("buildings", built.Count == 0 ? Texts.Line("info.none") : string.Join(", ", built))));
            lines.Add(town.LastBuilt != state.Date ? Texts.Line("info.built-nothing-today")
                : Texts.Line("info.built-today", ("building", town.LastBuiltName?.Text ?? Texts.Line("info.a-building"))));
        }
        else if (intel.Available is { } available)
        {
            lines.Add(Texts.Line("info.waiting-in-dwellings", ("army", ShownArmyText(state, available))));
        }

        if (detailed)
        {
            lines.Add(Texts.Line("info.sees", ("cells", town.ScoutingRadius)));
        }

        return new InfoSheet(town.Name, Texts.Line("info.town", ("type", town.TownType)), lines);
    }

    private static InfoLine OwnerLine(GameState state, PlayerId viewer, PlayerId? owner) =>
        owner is not { } o ? Texts.Line("info.no-owner") : o == viewer ? Texts.Line("info.owner-you") : Texts.Line("info.owner", ("player", state.GetPlayer(o).Name));

    /// <summary>An object under the fog, as the player last saw it: titled as it was seen (a town's name, a monster's creature, ADR-541).</summary>
    private static InfoSheet Remembered(GameState state, KnownObject known, bool detailed)
    {
        var lines = new List<InfoLine> { known.LastSeenDay is { } day ? Texts.Line("info.last-seen", ("day", day)) : Texts.Line("info.last-seen-here") };
        if (known.Owner is { } owner)
        {
            lines.Add(Texts.Line("info.owner-then", ("player", state.GetPlayer(owner).Name)));
        }

        if (detailed)
        {
            lines.Add(Id(known.Definition.Id));
        }

        return new InfoSheet(Presentation.MapCaptions.Name(known, state.Creatures), known.Definition.Kind.Name(), lines);
    }

    private static InfoSheet Ground(GameState state, MapPosition cell)
    {
        var lines = new List<InfoLine>();
        if (state.Map.GetRoad(cell) is var road and not RoadType.None)
        {
            lines.Add(Texts.Line("info.road", ("road", road.Name())));
        }

        if (state.Map.GetRiver(cell) is var river and not RiverType.None)
        {
            lines.Add(Texts.Line("info.river", ("river", river.Name())));
        }

        if (lines.Count == 0)
        {
            lines.Add(Texts.Line("info.open-ground"));
        }

        return new InfoSheet(state.Map.GetTerrain(cell).Name(), Texts.Line("info.terrain"), lines);
    }

    private static void AddGuard(GameState state, PlayerId viewer, GuardStack? guard, MapPosition at, List<InfoLine> lines)
    {
        if (guard is not { Count: { } count and > 0 })
        {
            return;
        }

        var shown = AdventureIntel.ScoutStacks(state, [new CreatureStack(guard.Creature, count)], at, null, viewer);
        lines.Add(Texts.Line("info.guarded-by", ("army", ShownArmyText(state, shown))));
    }

    /// <summary>Which of the viewer's heroes took the object's reward, for objects that give it once (to each hero or to the first).</summary>
    private static void AddVisits(GameState state, PlayerId viewer, MapObject mapObject, List<InfoLine> lines)
    {
        var scope = mapObject.Definition.VisitScope;
        if (scope == VisitScope.Unlimited)
        {
            return;
        }

        var own = mapObject.Visits.Heroes.Select(h => state.MapHero(h)).OfType<Heroes.Hero>().Where(h => h.Owner == viewer).Select(h => h.Name).ToList();
        if (scope == VisitScope.FirstVisitor)
        {
            lines.Add(own.Count > 0 ? Texts.Line("info.reward-taken") : Texts.Line("info.reward-first-visitor"));
            return;
        }

        lines.Add(own.Count > 0 ? Texts.Line("info.visited-by", ("heroes", string.Join(", ", own))) : Texts.Line("info.not-visited"));
    }
}
