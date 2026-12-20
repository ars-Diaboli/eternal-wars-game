using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Towns;

/// <summary>
/// Town rules as queries (ADR-030, ADR-046), shared by <see cref="TownService"/>, the editor, views and the AI. The
/// <c>Check…</c> methods return why something is not allowed, or null when it is.
/// </summary>
public static class TownRules
{
    /// <summary>A town builds at most this many of its nine dwellings (ADR-030).</summary>
    public const int MaxDwellings = 7;

    /// <summary>
    /// Whether the town may build nothing more today: one building a day (ADR-046), any number on an arena map's preparation day (ADR-097).
    /// </summary>
    public static bool HasBuiltToday(GameState state, Town town) => town.LastBuilt == state.Date && !ArenaRules.IsPreparationDay(state);

    /// <summary>
    /// The town as another town type (the editor's type change, a random town at game start, ADR-126): a town of <paramref name="definition"/>'s type
    /// with the same id, place, owner, garrison, governor and, unless it kept the old type's default name, name. Buildings the new type also has stay
    /// (at most its top level); each dwelling, and the creatures waiting in it, moves to the new type's line at the same place in the same tier.
    /// Fixed guild spells are of the old school and are dropped. The caller checks requirements (<see cref="UnmetRequirement"/>).
    /// </summary>
    public static Town Retyped(GameState state, Town town, Objects.MapObjectDefinition definition)
    {
        var townType = definition.Town ?? throw new ArgumentException($"{definition.Id} is not a town.", nameof(definition));
        var buildings = state.Buildings.For(townType);
        var lines = MatchLines(state.Creatures.BaseCreaturesOf(town.TownType).ToList(), state.Creatures.BaseCreaturesOf(townType).ToList());
        return new Town(town.Id, definition, town.Position, town.Owner, town.Name == town.Definition.Name ? null : town.Name,
            town.Buildings.Where(b => buildings.TownBuildings.Contains(b.Key)).ToDictionary(b => b.Key, b => Math.Min(b.Value, buildings.MaxLevel(b.Key))),
            Moved(town.Dwellings), Moved(town.Available), new Armies.Army(town.Garrison.Slots), town.LastBuilt) { Governor = town.Governor };

        Dictionary<Common.CreatureId, int> Moved(IReadOnlyDictionary<Common.CreatureId, int> values) =>
            values.Where(v => lines.ContainsKey(v.Key)).ToDictionary(v => lines[v.Key], v => v.Value);
    }

    /// <summary>Pairs each old line with the new type's line of the same tier at the same place in tier order; lines without a partner drop out.</summary>
    private static Dictionary<Common.CreatureId, Common.CreatureId> MatchLines(IReadOnlyList<CreatureDefinition> from, IReadOnlyList<CreatureDefinition> to)
    {
        var pairs = new Dictionary<Common.CreatureId, Common.CreatureId>();
        foreach (var tier in from.Select(l => l.Tier).Distinct())
        {
            var newLines = to.Where(l => l.Tier == tier).ToList();
            foreach (var (line, index) in from.Where(l => l.Tier == tier).Select((l, i) => (l, i)).Where(p => p.i < newLines.Count))
            {
                pairs[line.Id] = newLines[index].Id;
            }
        }

        return pairs;
    }

    /// <summary>
    /// Extra weekly growth of a town's dwellings from its fort (ADR-066, HoMM3): +50 % with the Citadel (fort 2), +100 %
    /// with the Castle (fort 3), none below. Map dwellings (<see cref="Objects.CreatureDwelling"/>) never get it.
    /// </summary>
    public static int GrowthBonusPercent(Town town) => GrowthBonusPercent(town.Level(BuiltInBuildings.Fort));

    /// <summary>The fort's growth percent at <paramref name="fortLevel"/> (<see cref="GrowthBonusPercent(Town)"/>).</summary>
    public static int GrowthBonusPercent(int fortLevel) => fortLevel switch
    {
        >= 3 => 100,
        2 => 50,
        _ => 0,
    };

    /// <summary>
    /// How many creatures of <paramref name="line"/> the town's dwelling adds on the Monday of <paramref name="date"/>'s week and opens with in
    /// it (the game's date when null; the first week for the catalog overload): the creature's growth that week
    /// (<see cref="CreatureDefinition.GrowthIn"/>, ADR-509) plus the fort bonus (<see cref="GrowthBonusPercent(Town)"/>) and <paramref name="extraPercent"/>, the bonus rounded down
    /// (growth 1 stays 1 with a Citadel), then the flat bonus of the tier's growth building (<see cref="GrowthBuildingBonus"/>, not raised by
    /// the fort), and last the Grail building's <see cref="GrailGrowthPercent"/> on all of it (ADR-130). Whether the dwelling is built is not checked.
    /// </summary>
    public static int WeeklyGrowth(GameState state, Town town, CreatureDefinition line, int extraPercent = 0, GameDate? date = null) =>
        WeeklyGrowth(state.Buildings, town, line, extraPercent, date ?? state.Date);

    /// <inheritdoc cref="WeeklyGrowth(GameState, Town, CreatureDefinition, int, GameDate?)"/>
    public static int WeeklyGrowth(BuildingCatalog buildings, Town town, CreatureDefinition line, int extraPercent = 0, GameDate? date = null)
    {
        var week = line.GrowthIn(date ?? GameDate.First);
        var growth = week + (week * (GrowthBonusPercent(town) + extraPercent) / 100) + GrowthBuildingBonus(buildings, town, line.Tier);
        return town.Level(BuiltInBuildings.Grail) > 0 ? growth + (growth * GrailGrowthPercent / 100) : growth;
    }

    /// <summary>The first stock of a new dwelling, including the owner's growth artifacts, before any week event.</summary>
    public static int FirstStock(GameState state, Town town, CreatureDefinition line) =>
        WeeklyGrowth(state, town, line, ArtifactGrowthPercent(state, town));

    /// <summary>
    /// What the town's dwelling of <paramref name="line"/> adds next Monday, before that week's event (not known yet): <see cref="WeeklyGrowth(GameState, Town, CreatureDefinition, int, GameDate?)"/>
    /// in next Monday's week with the owner's growth artifacts as worn now (<see cref="ArtifactGrowthPercent"/>), as Monday's growth reckons it
    /// (<see cref="TownCalendar"/>). Every screen that shows next week's growth shows this.
    /// </summary>
    public static int NextWeekGrowth(GameState state, Town town, CreatureDefinition line) =>
        WeeklyGrowth(state, town, line, ArtifactGrowthPercent(state, town), state.Date.NextMonday);

    /// <summary>The Grail building's extra growth (ADR-130): on the week's growth after the growth buildings, rounded down.</summary>
    public const int GrailGrowthPercent = 50;

    /// <summary>
    /// The flat weekly bonus the town's growth buildings give every dwelling of <paramref name="tier"/> (ADR-071, TOWN-1; placeholder +5 for
    /// tier 1, +2 for tier 2): the <see cref="BuildingLevel.Growth"/> of each built building's highest level.
    /// </summary>
    public static int GrowthBuildingBonus(BuildingCatalog buildings, Town town, int tier)
    {
        var own = buildings.For(town.TownType);
        return own.TownBuildings.Where(b => town.Level(b) > 0)
            .Select(b => own.Get(b, Math.Min(town.Level(b), own.MaxLevel(b))).Growth)
            .Where(g => g is not null && g.Tier == tier)
            .Sum(g => g!.Amount);
    }

    /// <summary>
    /// The growth percent the owner's heroes' artifacts add to every town of the owner (the Legion pieces, ADR-111): the sum over its heroes on the
    /// map, none for a neutral town.
    /// </summary>
    public static int ArtifactGrowthPercent(GameState state, Town town) =>
        town.Owner is { } owner ? state.AllHeroesOf(owner).Sum(h => h.Bonus.GrowthPercent) : 0;

    /// <summary>
    /// The first requirement the town lacks for a line's dwelling at <paramref name="level"/> (every level up to it counts),
    /// or null: the editor asks before pre-building a dwelling (every dwelling needs the fort, ADR-066).
    /// </summary>
    public static string? UnmetDwellingRequirement(GameState state, Town town, CreatureDefinition line, int level)
    {
        var building = BuiltInBuildings.Dwelling(line.Tier);
        for (var l = 1; l <= Math.Min(level, Buildings(state, town).MaxLevel(building)); l++)
        {
            var row = Buildings(state, town).Get(building, l);
            if (row.Requires.FirstOrDefault(r => Level(state, town, r.Building) < r.Level) is { } missing)
            {
                return $"{row.Name} needs {Buildings(state, town).Get(missing.Building, missing.Level).Name}.";
            }
        }

        return null;
    }

    /// <summary>The buildings of the town's type: the shared list with its own rows (ADR-070, TOWN-3).</summary>
    public static BuildingCatalog Buildings(GameState state, Town town) => state.Buildings.For(town.TownType);

    /// <summary>
    /// Why the town may not have this level because it is a second Capitol of its owner (ADR-070, TOWN-3), or null. A town
    /// without an owner never refuses.
    /// </summary>
    public static string? CheckCapitol(GameState state, Town town, BuildingLevel level) =>
        level.Building == BuiltInBuildings.TownHall && level.Level >= BuiltInBuildings.CapitolLevel && town.Owner is { } owner
        && CapitolOf(state, owner, except: town) is { } other
            ? $"{other.Name} is already your Capitol; a player has only one."
            : null;

    /// <summary>The Capitol needs this many dwellings of tiers 1 to <see cref="CapitolDwellingTopTier"/> (ADR-291): with the 7-of-9 rule, every one those tiers may have.</summary>
    public const int CapitolDwellings = 6;

    /// <summary>The highest tier whose dwellings count for the Capitol (ADR-291).</summary>
    public const int CapitolDwellingTopTier = 4;

    /// <summary>
    /// Why the town may not have this level because it lacks the dwellings the Capitol needs (ADR-291), or null:
    /// <see cref="CapitolDwellings"/> built dwellings of tiers 1–4 (fewer when the town type has fewer such lines).
    /// <paramref name="dwellingLevel"/> overrides a line's dwelling level, for the editor's "what if".
    /// </summary>
    public static string? CheckCapitolDwellings(GameState state, Town town, BuildingLevel level, Func<CreatureDefinition, int>? dwellingLevel = null)
    {
        if (level.Building != BuiltInBuildings.TownHall || level.Level < BuiltInBuildings.CapitolLevel)
        {
            return null;
        }

        var lines = Lines(state, town).Where(l => l.Tier <= CapitolDwellingTopTier).ToList();
        var needed = Math.Min(CapitolDwellings, lines.Count);
        var built = lines.Count(l => (dwellingLevel?.Invoke(l) ?? town.DwellingLevel(l.Id)) > 0);
        return built < needed ? $"{level.Name} needs {needed} dwellings of tiers 1–{CapitolDwellingTopTier} ({built} built)." : null;
    }

    /// <summary>The owner's town with a Capitol (town hall 4), other than <paramref name="except"/>, or null.</summary>
    public static Town? CapitolOf(GameState state, PlayerId owner, Town? except = null) =>
        state.ObjectsOf<Town>().Where(t => t.Owner == owner && t != except && t.Level(BuiltInBuildings.TownHall) >= BuiltInBuildings.CapitolLevel)
            .OrderBy(t => t.Id.Value).FirstOrDefault();

    /// <summary>The town type's creature lines (base creatures, tier order): its nine dwellings.</summary>
    public static IReadOnlyList<CreatureDefinition> Lines(GameState state, Town town) => state.Creatures.BaseCreaturesOf(town.TownType);

    /// <summary>The line a creature is recruited from: its own line or, for an upgraded creature, its base line.</summary>
    public static CreatureDefinition? LineOf(GameState state, Town town, Common.CreatureId creature) =>
        Lines(state, town).FirstOrDefault(l => l.Id == creature || l.UpgradesTo == creature);

    /// <summary>An own hero standing on the town's entrance: recruits and garrison stacks can go to it.</summary>
    public static Hero? VisitingHero(GameState state, Town town) =>
        state.HeroAt(town.VisitPosition) is { } hero && hero.Owner == town.Owner ? hero : null;

    /// <summary>The level a building has in the town; a dwelling id (<c>dwelling-3</c>) counts its best dwelling of that tier.</summary>
    public static int Level(GameState state, Town town, Common.BuildingId building) =>
        BuiltInBuildings.DwellingTier(building) is { } tier
            ? Lines(state, town).Where(l => l.Tier == tier).Select(l => town.DwellingLevel(l.Id)).DefaultIfEmpty(0).Max()
            : town.Level(building);

    /// <summary>The next level of a building, or null when it is fully built.</summary>
    public static BuildingLevel? NextLevel(GameState state, Town town, Common.BuildingId building)
    {
        var level = town.Level(building) + 1;
        return level <= Buildings(state, town).MaxLevel(building) ? Buildings(state, town).Get(building, level) : null;
    }

    /// <summary>The next level of a line's dwelling (build, then upgrade), or null when there is none.</summary>
    public static BuildingLevel? NextDwellingLevel(GameState state, Town town, CreatureDefinition line)
    {
        var level = town.DwellingLevel(line.Id) + 1;
        var building = BuiltInBuildings.Dwelling(line.Tier);
        return level > Buildings(state, town).MaxLevel(building) || (level >= 2 && line.UpgradesTo is null)
            ? null
            : Buildings(state, town).Get(building, level);
    }

    /// <summary>Whether the town may build the next level of <paramref name="building"/> today.</summary>
    public static string? CheckBuild(GameState state, Town town, Common.BuildingId building)
    {
        if (BuiltInBuildings.DwellingTier(building) is not null || !Buildings(state, town).Contains(building))
        {
            return $"Unknown town building '{building}'.";
        }

        if (building == BuiltInBuildings.Grail && town.Level(building) == 0)
        {
            return $"{Buildings(state, town).Get(building, 1).Name} is raised only around the Grail: bring it into the town.";
        }

        return NextLevel(state, town, building) is { } next ? CheckLevel(state, town, next) : $"{building} is fully built.";
    }

    /// <summary>Whether the town may build (or upgrade) the dwelling of <paramref name="line"/> today.</summary>
    public static string? CheckDwelling(GameState state, Town town, Common.CreatureId line)
    {
        if (Lines(state, town).FirstOrDefault(l => l.Id == line) is not { } definition)
        {
            return $"{town.Name} has no dwelling for '{line}'.";
        }

        if (NextDwellingLevel(state, town, definition) is not { } next)
        {
            return $"The {definition.Name} dwelling is fully built.";
        }

        if (next.Level == 1 && CheckDwellingChoice(state, town, line, 1) is { } refusal)
        {
            return refusal;
        }

        return CheckLevel(state, town, next);
    }

    /// <summary>
    /// The 7-of-9 rule (ADR-030): at most <see cref="MaxDwellings"/> dwellings, and never so many that a tier could no
    /// longer get one. Checks the town as it would be with <paramref name="line"/> at <paramref name="level"/>;
    /// <paramref name="dwellingLevel"/> overrides the other lines' dwelling levels, for the editor's "what if" (a map event's Builds, ADR-547).
    /// </summary>
    public static string? CheckDwellingChoice(GameState state, Town town, Common.CreatureId line, int level, Func<CreatureDefinition, int>? dwellingLevel = null)
    {
        var lines = Lines(state, town);
        var built = lines.Where(l => l.Id == line ? level > 0 : (dwellingLevel?.Invoke(l) ?? town.DwellingLevel(l.Id)) > 0).ToList();
        if (built.Count > MaxDwellings)
        {
            return $"A town builds at most {MaxDwellings} of its {lines.Count} dwellings.";
        }

        var emptyTiers = lines.Select(l => l.Tier).Distinct().Where(t => built.All(b => b.Tier != t)).ToList();
        return emptyTiers.Count > MaxDwellings - built.Count
            ? $"That would leave no room for a tier {emptyTiers[0]} dwelling."
            : null;
    }

    public static IReadOnlyList<WarMachineSlot> BlacksmithStock(TownTypeId town) =>
        town.Value is TownIds.Haven or TownIds.Sylvan or TownIds.Dungeon or TownIds.SwampBestiary or TownIds.DragonUtopia
            ? [WarMachineSlot.Offensive, WarMachineSlot.Tent]
            : [WarMachineSlot.Offensive, WarMachineSlot.Cart];

    /// <summary>
    /// Whether the visiting hero may buy a war machine here (ADR-056): the town has a blacksmith, an own hero is on the
    /// entrance, it does not own that machine yet, and the owner can pay.
    /// </summary>
    public static string? CheckBuyWarMachine(GameState state, Town town, Battles.WarMachineSlot slot)
    {
        if (town.Level(BuiltInBuildings.Blacksmith) < 1)
        {
            return $"{town.Name} has no blacksmith.";
        }

        if (VisitingHero(state, town) is not { } hero)
        {
            return $"No own hero is visiting {town.Name}.";
        }

        if (!BlacksmithStock(town.TownType).Contains(slot))
        {
            return $"{town.Name}'s blacksmith does not sell that machine.";
        }

        if (slot == WarMachineSlot.Offensive && WarMachines.OffensiveFor(town.TownType) != WarMachines.OffensiveFor(ProgressionService.TownOf(state, hero)))
        {
            return $"{hero.Name} uses a {WarMachineName(state, hero, slot)}.";
        }

        if (hero.WarMachines.Contains(slot))
        {
            return $"{hero.Name} already has a {WarMachineName(state, hero, slot)}.";
        }

        return town.Owner is { } owner && !state.GetPlayer(owner).Resources.CanAfford(Battles.WarMachines.Cost(slot))
            ? $"Not enough gold for a {WarMachineName(state, hero, slot)}."
            : null;
    }

    /// <summary>
    /// Why the visiting hero cannot move into the town's garrison (ADR-112), or null: the town has no garrison hero yet and the hero's stacks fit into
    /// the garrison's (merging with stacks of the same creature).
    /// </summary>
    public static string? CheckEnterGarrison(GameState state, Town town)
    {
        if (VisitingHero(state, town) is not { } hero)
        {
            return $"No own hero is visiting {town.Name}.";
        }

        if (town.GarrisonHero is { } inside)
        {
            return $"{inside.Name} already holds the garrison of {town.Name}.";
        }

        return Merged(town.Garrison, hero.Army) is null ? $"{hero.Name}'s army does not fit into the garrison." : null;
    }

    /// <summary>
    /// Why the garrison hero cannot come out (ADR-112), or null: someone stands on the entrance, the garrison it would lead is empty, or the player
    /// already has as many heroes on the map as it may (TOWN-8).
    /// </summary>
    public static string? CheckLeaveGarrison(GameState state, Town town)
    {
        if (town.GarrisonHero is not { } hero)
        {
            return $"{town.Name} has no garrison hero.";
        }

        if (state.HeroAt(town.VisitPosition) is not null)
        {
            return $"Someone stands at the entrance of {town.Name}.";
        }

        if (town.Garrison.IsEmpty)
        {
            return $"{hero.Name} has no troops to lead out.";
        }

        // Coming out adds a hero to the map, not to the player: only the map's heroes count.
        var limit = state.HeroLimit(hero.Owner);
        return state.HeroesOf(hero.Owner).Count() < limit ? null
            : limit == 1 ? "You already have a hero on the map."
            : $"You already have {limit} heroes on the map.";
    }

    /// <summary>
    /// Why the garrison hero and the visiting hero cannot change places (ADR-294), or null: both must be there, and the garrison the garrison hero
    /// would lead out must have troops. Each hero keeps its own troops, so nothing has to fit and the heroes on the map stay as many.
    /// </summary>
    public static string? CheckSwapHeroes(GameState state, Town town)
    {
        if (town.GarrisonHero is not { } inside)
        {
            return $"{town.Name} has no garrison hero.";
        }

        if (VisitingHero(state, town) is null)
        {
            return $"No own hero is visiting {town.Name}.";
        }

        return town.Garrison.IsEmpty ? $"{inside.Name} has no troops to lead out." : null;
    }

    /// <summary>
    /// Why the visiting hero and the garrison hero cannot open their exchange (HXS-6, ADR-407), or null: both must be there. The garrison is the
    /// garrison hero's army in it.
    /// </summary>
    public static string? CheckExchange(GameState state, Town town)
    {
        if (town.GarrisonHero is null)
        {
            return $"{town.Name} has no garrison hero.";
        }

        return VisitingHero(state, town) is null ? $"No own hero is visiting {town.Name}." : null;
    }

    /// <summary>The longest name a player may give its town (ADR-296).</summary>
    public const int MaxNameLength = 32;

    /// <summary>Why <paramref name="name"/> cannot be a town's name (ADR-296), or null: one line of 1 to <see cref="MaxNameLength"/> characters once trimmed.</summary>
    public static string? CheckName(string? name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            return "A town needs a name.";
        }

        if (trimmed.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029'))
        {
            return "A town's name is one line.";
        }

        return trimmed.Length > MaxNameLength ? $"A town's name has at most {MaxNameLength} characters." : null;
    }

    /// <summary>The garrison with <paramref name="army"/>'s stacks added, or null when they do not fit.</summary>
    internal static Armies.Army? Merged(Armies.Army garrison, Armies.Army army)
    {
        var merged = new Armies.Army(garrison.Slots);
        return army.Stacks.All(s => merged.TryAdd(s.Stack)) ? merged : null;
    }

    /// <summary>Owning a different faction's offensive machine does not mean owning this blacksmith's model.</summary>
    public static bool OwnsMachine(GameState state, Hero hero, WarMachineSlot slot, WarMachineKind kind) =>
        hero.WarMachines.Contains(slot) && WarMachines.KindOf(slot, ProgressionService.TownOf(state, hero)) == kind;

    /// <summary>The machine a hero gets for a slot: its own town's offensive machine, wherever it is bought.</summary>
    public static string WarMachineName(GameState state, Hero hero, Battles.WarMachineSlot slot) =>
        Battles.WarMachines.Definition(Battles.WarMachines.KindOf(slot, ProgressionService.TownOf(state, hero))).Name;

    /// <summary>What a building level costs this town: its price less the governor's Stewardship discount (ADR-063).</summary>
    public static ResourceSet BuildCost(GameState state, Town town, BuildingLevel level) =>
        StewardshipRules.DiscountBuilding(state, town, level.Cost);

    /// <summary>What one creature costs to recruit in this town, after the governor's Stewardship discount.</summary>
    public static ResourceSet CreatureCost(GameState state, Town town, CreatureDefinition creature) =>
        StewardshipRules.DiscountCreatures(state, town, creature.Cost);

    /// <summary>Gold and resources for <paramref name="count"/> creatures recruited in this town.</summary>
    public static ResourceSet RecruitCost(GameState state, Town town, CreatureDefinition creature, int count) =>
        CreatureCost(state, town, creature) * count;

    /// <summary>How many of something costing <paramref name="each"/> the resources pay for, at most <paramref name="limit"/>.</summary>
    public static int MaxAffordable(ResourceSet resources, ResourceSet each, int limit) =>
        Math.Max(0, Enum.GetValues<ResourceType>().Where(t => each[t] > 0).Select(t => resources[t] / each[t]).Append(limit).Min());

    /// <summary>
    /// Why the town cannot upgrade a stack of <paramref name="creature"/> (ADR-294: the army bar's upgrade badge), or null: the town has the line, the
    /// line has an upgrade and its dwelling is upgraded. The price is <see cref="UpgradeCost"/>; whether the player can pay is the command's.
    /// </summary>
    public static string? CheckUpgradeLine(GameState state, Town town, Common.CreatureId creature, out CreatureDefinition? line)
    {
        line = Lines(state, town).FirstOrDefault(l => l.Id == creature && l.UpgradesTo is not null);
        if (line is null)
        {
            return $"{town.Name} cannot upgrade {creature}.";
        }

        return town.DwellingLevel(line.Id) < 2 ? $"The {line.Name} dwelling is not upgraded." : null;
    }

    /// <summary>The price difference for upgrading <paramref name="count"/> creatures of a line.</summary>
    public static ResourceSet UpgradeCost(GameState state, Town town, CreatureDefinition line, int count) =>
        StewardshipRules.DiscountCreatures(state, town, state.Creatures.Get(line.UpgradesTo!.Value).Cost - line.Cost) * count;

    /// <summary>What an owned town pays every day: the income of the highest level of every building.</summary>
    public static ResourceSet DailyIncome(GameState state, Town town) =>
        town.Buildings
            .Where(b => Buildings(state, town).Contains(b.Key))
            .Aggregate(ResourceSet.Empty, (total, b) => total + Buildings(state, town).Get(b.Key, Math.Min(b.Value, Buildings(state, town).MaxLevel(b.Key))).Income);

    /// <summary>
    /// The first requirement a built level lacks (every level up to the built one counts), or null when the town is
    /// consistent. Checks the town as it would be with <paramref name="building"/> at <paramref name="level"/>: the editor
    /// asks before pre-building or removing something, the validator for whole maps. <paramref name="dwellingLevel"/> overrides a line's dwelling
    /// level in the same way (the Capitol needs dwellings, ADR-291).
    /// </summary>
    public static string? UnmetRequirement(
        GameState state, Town town, Common.BuildingId? building = null, int level = 0, Func<CreatureDefinition, int>? dwellingLevel = null)
    {
        int DwellingOf(CreatureDefinition line) => dwellingLevel?.Invoke(line) ?? town.DwellingLevel(line.Id);
        int LevelOf(Common.BuildingId id) =>
            id == building ? level
            : BuiltInBuildings.DwellingTier(id) is { } tier ? Lines(state, town).Where(l => l.Tier == tier).Select(DwellingOf).DefaultIfEmpty(0).Max()
            : town.Level(id);

        var built = Buildings(state, town).TownBuildings.Select(b => (Building: b, Level: Math.Min(LevelOf(b), Buildings(state, town).MaxLevel(b))))
            .Concat(Lines(state, town).Select(l => (Building: BuiltInBuildings.Dwelling(l.Tier), Level: DwellingOf(l))));
        foreach (var (id, top) in built)
        {
            for (var l = 1; l <= top; l++)
            {
                var row = Buildings(state, town).Get(id, l);
                if (row.Requires.FirstOrDefault(r => LevelOf(r.Building) < r.Level) is { } missing)
                {
                    return $"{row.Name} needs {Buildings(state, town).Get(missing.Building, missing.Level).Name}.";
                }
            }
        }

        var hall = Math.Min(LevelOf(BuiltInBuildings.TownHall), Buildings(state, town).MaxLevel(BuiltInBuildings.TownHall));
        return hall >= BuiltInBuildings.CapitolLevel
            ? CheckCapitolDwellings(state, town, Buildings(state, town).Get(BuiltInBuildings.TownHall, hall), DwellingOf)
            : null;
    }

    private static string? CheckLevel(GameState state, Town town, BuildingLevel level)
    {
        if (HasBuiltToday(state, town))
        {
            return $"{town.Name} has already built something today.";
        }

        if (level.Requires.FirstOrDefault(r => Level(state, town, r.Building) < r.Level) is { } missing)
        {
            return $"{level.Name} needs {Buildings(state, town).Get(missing.Building, missing.Level).Name} first.";
        }

        if (CheckCapitolDwellings(state, town, level) is { } dwellings)
        {
            return dwellings;
        }

        if (CheckCapitol(state, town, level) is { } capitol)
        {
            return capitol;
        }

        return town.Owner is { } owner && !state.GetPlayer(owner).Resources.CanAfford(BuildCost(state, town, level))
            ? $"Not enough resources for {level.Name}."
            : null;
    }
}
