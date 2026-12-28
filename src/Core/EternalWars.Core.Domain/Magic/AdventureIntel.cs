using System.Globalization;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Magic;

/// <summary>
/// A creature stack as a player is shown it (ADR-125): <paramref name="Count"/> is null when it is hidden (by Veil, or because the player's
/// Scouting does not show it), and then only the range <paramref name="Min"/>–<paramref name="Max"/> of its amount word is known
/// (<paramref name="Max"/> null: open-ended, a legion).
/// </summary>
public sealed record ShownStack(Common.CreatureId Creature, int? Count, int Min, int? Max)
{
    /// <summary>The amount word with its range, such as "a pack (10–19)" or "a legion (1000+)".</summary>
    public string Amount => AdventureIntel.AmountText(Min);

    /// <summary>The count, or what a hidden one is taken for: the middle of its range, a legion as its least (the AI's reading, ADR-125).</summary>
    public int Estimate => Count ?? (Max is { } max ? (Min + max) / 2 : Min);
}

/// <summary>
/// A hero or a neutral stack as an information spell shows it: a hero (<paramref name="Hero"/>, its <paramref name="Owner"/>, its worn
/// artifacts unless hidden) or a map monster (<paramref name="Monster"/>). <paramref name="Veiled"/>: Veil hides the counts.
/// <paramref name="Details"/>: what Scouting tells of a hero beyond its army (<see cref="AdventureIntel.ScoutHero"/>), null when nothing.
/// </summary>
public sealed record ShownArmy(
    MapPosition Position, string Name, HeroId? Hero, PlayerId? Owner, MapObjectId? Monster, IReadOnlyList<ShownStack> Stacks,
    IReadOnlyList<Common.ArtifactId> Artifacts, bool Veiled, bool ArtifactsHidden, ScoutedHero? Details = null);

/// <summary>What Detect Magic found in a map object: its name, where it is, and one line per thing it holds.</summary>
public sealed record DetectedObject(MapObjectId Object, string Name, MapPosition Position, IReadOnlyList<string> Contents);

/// <summary>What Ledger of Ages tells: next week's event and the enemy heroes it reads (in sight; at rank II also those inside towns).</summary>
public sealed record LedgerReport(Turns.WeekEvent NextWeek, IReadOnlyList<ShownArmy> Heroes);

/// <summary>
/// An enemy town as Eavesdrop (or Scouting, <see cref="AdventureIntel.ScoutTown"/>) shows it, read-only: its buildings (name and level), the
/// creatures waiting in its dwellings, the garrison, the hero inside and the hero at the gate. Null <paramref name="Buildings"/> or
/// <paramref name="Available"/>: not shown.
/// </summary>
public sealed record TownIntel(
    MapObjectId Town, string Name, Common.TownTypeId TownType, PlayerId? Owner, IReadOnlyList<string>? Buildings, IReadOnlyList<ShownStack>? Available,
    IReadOnlyList<ShownStack> Garrison, ShownArmy? GarrisonHero, ShownArmy? VisitingHero);

/// <summary>
/// The queries behind the information spells (Distant Vision, Detect Magic, Grave Whisper III, Ledger of Ages, Eavesdrop) and how a player is
/// shown armies it does not own (Veil; Scouting, ADR-125, in AdventureIntel.Scouting.cs). Pure functions of the state.
/// </summary>
public static partial class AdventureIntel
{
    /// <summary>
    /// The amount words' keys and where each starts (ADR-125): a few 1–4, several 5–9, a pack 10–19, lots 20–49, a horde 50–99, a throng
    /// 100–249, a swarm 250–499, zounds 500–999, a legion 1000+.
    /// </summary>
    private static readonly (int From, string Word)[] Amounts =
    [
        (1, Texts.Key("amount.few")), (5, Texts.Key("amount.several")), (10, Texts.Key("amount.pack")), (20, Texts.Key("amount.lots")),
        (50, Texts.Key("amount.horde")), (100, Texts.Key("amount.throng")), (250, Texts.Key("amount.swarm")), (500, Texts.Key("amount.zounds")),
        (1000, Texts.Key("amount.legion")),
    ];

    private static int AmountIndex(int count)
    {
        var index = 0;
        while (index + 1 < Amounts.Length && count >= Amounts[index + 1].From)
        {
            index++;
        }

        return index;
    }

    /// <summary>The word for a stack's size when its count is hidden: "a few" … "a legion".</summary>
    public static string AmountWord(int count) => Texts.Line(Amounts[AmountIndex(count)].Word);

    /// <summary>The range of the word a count falls in: (10, 19) for a pack, (1000, null) for a legion.</summary>
    public static (int Min, int? Max) AmountRange(int count)
    {
        var index = AmountIndex(count);
        return (Amounts[index].From, index + 1 < Amounts.Length ? Amounts[index + 1].From - 1 : null);
    }

    /// <summary>The word with its range, as every screen shows a hidden count: "a pack (10–19)", "a legion (1000+)".</summary>
    public static string AmountText(int count) => AmountRange(count) switch
    {
        (var min, { } max) => string.Create(CultureInfo.InvariantCulture, $"{AmountWord(count)} ({min}–{max})"),
        (var min, null) => string.Create(CultureInfo.InvariantCulture, $"{AmountWord(count)} ({min}+)"),
    };

    /// <summary>One stack as shown: exact, or only its amount's range.</summary>
    public static ShownStack Shown(Common.CreatureId creature, int count, bool hidden)
    {
        var (min, max) = AmountRange(count);
        return new ShownStack(creature, hidden ? null : count, min, max);
    }

    /// <summary>The stacks of an army as shown: exact, or with the counts hidden.</summary>
    public static IReadOnlyList<ShownStack> Stacks(IEnumerable<CreatureStack> stacks, bool hidden) =>
        [.. stacks.Select(s => Shown(s.Creature, s.Count, hidden))];

    /// <summary>
    /// How <paramref name="viewer"/> is shown <paramref name="hero"/>'s army (the one query every screen showing another player's hero uses):
    /// the counts are hidden from other players while it is under Veil, and its artifacts too from Veil II on.
    /// </summary>
    public static ShownArmy ShowHero(GameState state, Hero hero, PlayerId viewer)
    {
        var veil = hero.Owner == viewer ? 0 : AdventureMagic.VeilRank(hero);
        var artifactsHidden = veil >= 2;
        return new ShownArmy(
            hero.Position, hero.Name, hero.Id, hero.Owner, null, Stacks(hero.Army.Stacks.Select(s => s.Stack), veil >= 1),
            artifactsHidden ? [] : [.. hero.Artifacts.AllWorn.Select(w => w.Id)], veil >= 1, artifactsHidden);
    }

    /// <summary>A neutral map stack as shown: always exact.</summary>
    public static ShownArmy ShowMonster(GameState state, MonsterGuard monster) =>
        new(monster.Position, state.Creatures.TryGet(monster.Creature, out var creature) ? creature.Name : monster.Creature.Value, null, null, monster.Id,
            monster.Count is { } count ? [Shown(monster.Creature, count, hidden: false)] : [], [], false, false);

    /// <summary>
    /// Distant Vision: the other players' heroes and the neutral stacks within <paramref name="radius"/> of <paramref name="center"/>, on tiles
    /// the viewer has explored, or anywhere with <paramref name="underFog"/> (rank III); heroes first, by id, then the stacks by id. A tournament's player
    /// sees only inside its own zone (<see cref="TournamentRules.Reaches"/>).
    /// </summary>
    public static IReadOnlyList<ShownArmy> ArmiesAround(GameState state, PlayerId viewer, MapPosition center, int radius, bool underFog)
    {
        bool Seen(MapPosition position) =>
            FogOfWar.IsWithinRadius(center, position, radius) && (underFog || state.Fog.IsExplored(viewer, position)) && TournamentRules.Reaches(state, viewer, position);
        return
        [
            .. state.Heroes.Where(h => h.Owner != viewer && Seen(h.Position)).OrderBy(h => h.Id.Value).Select(h => ShowHero(state, h, viewer)),
            .. MonstersAround(state, viewer, center, radius, underFog),
        ];
    }

    /// <summary>The neutral map stacks within the radius (Grave Whisper III shows their numbers), by id; in a tournament only those in the viewer's zone.</summary>
    public static IReadOnlyList<ShownArmy> MonstersAround(GameState state, PlayerId viewer, MapPosition center, int radius, bool underFog = true) =>
    [
        .. state.ObjectsOf<MonsterGuard>()
            .Where(m => FogOfWar.IsWithinRadius(center, m.Position, radius) && (underFog || state.Fog.IsExplored(viewer, m.Position))
                && TournamentRules.Reaches(state, viewer, m.Position))
            .OrderBy(m => m.Id.Value).Select(m => ShowMonster(state, m)),
    ];

    /// <summary>
    /// Ledger of Ages: next week's event and the enemy heroes the viewer sees on the map; with <paramref name="inTowns"/> (rank II) also the
    /// enemy heroes inside towns whose entrance it has explored.
    /// </summary>
    public static LedgerReport Ledger(GameState state, PlayerId viewer, bool inTowns)
    {
        var heroes = state.Heroes.Where(h => state.AreEnemies(viewer, h.Owner) && state.CanSee(viewer, h)).OrderBy(h => h.Id.Value).ToList();
        if (inTowns)
        {
            heroes.AddRange(state.ObjectsOf<Town>()
                .Where(t => t.GarrisonHero is { } inside && state.AreEnemies(viewer, inside.Owner) && state.Fog.IsExplored(viewer, t.VisitPosition))
                .OrderBy(t => t.Id.Value).Select(t => t.GarrisonHero!));
        }

        return new LedgerReport(state.NextWeekEvent, [.. heroes.Select(h => ShowHero(state, h, viewer))]);
    }

    /// <summary>Eavesdrop: what the town's screen would show, read-only.</summary>
    public static TownIntel Town(GameState state, Town town, PlayerId viewer)
    {
        var catalog = state.Buildings.For(town.TownType);
        var buildings = town.Buildings.Where(b => b.Value > 0).OrderBy(b => b.Key)
            .Select(b => catalog.MaxLevel(b.Key) >= b.Value ? $"{Texts.Shown(catalog.Get(b.Key, b.Value).Name)} ({b.Value})" : $"{b.Key} ({b.Value})")
            .ToList();
        var available = town.Available.Where(a => a.Value > 0).OrderBy(a => a.Key)
            .Select(a => Shown(a.Key, a.Value, hidden: false)).ToList();
        var veiledInside = town.GarrisonHero is { } inside && inside.Owner != viewer && AdventureMagic.VeilRank(inside) >= 1;
        return new TownIntel(
            town.Id, town.Name, town.TownType, town.Owner, buildings, available, Stacks(town.Garrison.Stacks.Select(s => s.Stack), veiledInside),
            town.GarrisonHero is { } garrisonHero ? ShowHero(state, garrisonHero, viewer) : null,
            state.HeroAt(town.VisitPosition) is { } visitor && visitor.Owner == town.Owner ? ShowHero(state, visitor, viewer) : null);
    }

    /// <summary>
    /// Detect Magic: every map object within <paramref name="radius"/> of <paramref name="center"/> (by its entrance) that holds something, by
    /// id, with its contents; <paramref name="bankRewards"/> (rank III) adds what creature banks pay. A tournament's <paramref name="viewer"/> detects only
    /// inside its own zone (<see cref="TournamentRules.Reaches"/>).
    /// </summary>
    public static IReadOnlyList<DetectedObject> ObjectsAround(GameState state, PlayerId viewer, MapPosition center, int radius, bool bankRewards) =>
    [
        .. state.Objects.Where(o => FogOfWar.IsWithinRadius(center, o.VisitPosition, radius) && TournamentRules.Reaches(state, viewer, o.VisitPosition))
            .OrderBy(o => o.Id.Value)
            .Select(o => (Object: o, Contents: Contents(state, o, bankRewards)))
            .Where(o => o.Contents.Count > 0)
            .Select(o => new DetectedObject(o.Object.Id, o.Object.Definition.Name, o.Object.VisitPosition, o.Contents)),
    ];

    /// <summary>What a map object holds, one line per thing; empty for objects that hold nothing worth showing (gates, signs, scenery …).</summary>
    public static IReadOnlyList<string> Contents(GameState state, MapObject mapObject, bool bankRewards)
    {
        string Creature(Common.CreatureId id) => state.Creatures.TryGet(id, out var creature) ? creature.Name : id.Value;
        string Artifact(Common.ArtifactId id) => state.Artifacts.TryGet(id, out var artifact) ? artifact.Name : id.Value;
        string Stack(CreatureStack s) => string.Create(CultureInfo.InvariantCulture, $"{s.Count} {Creature(s.Creature)}");
        string Guard(IEnumerable<CreatureStack> stacks) => Texts.Line("contents.guard", ("army", string.Join(", ", stacks.Select(Stack))));
        string GuardOf(GuardStack guard) => Texts.Line("contents.guard", ("army", $"{(guard.Count is { } count ? $"{count} " : "")}{Creature(guard.Creature)}"));
        var lines = new List<string>();
        switch (mapObject)
        {
            case TreasureChest chest:
                lines.Add(chest.FixedValues is { } values
                    ? Texts.Line("contents.chest", ("gold", values.Gold), ("experience", values.Experience))
                    : Texts.Line("contents.chest-rolled"));
                break;
            case ArtifactPickup pickup when pickup.Artifact is { } artifact:
                lines.Add(Artifact(artifact));
                break;
            case ResourcePile pile when pile.Amount is { } amount:
                lines.Add(Texts.Line("info.amount-of", ("amount", amount), ("resource", pile.Resource.NameInSentence())));
                break;
            case CreatureBank bank when bank.IsGuarded:
                lines.Add(Guard(bank.Guard));
                if (bankRewards)
                {
                    lines.Add(Texts.Line("contents.reward", ("things", string.Join(", ", new[] { bank.RewardArtifact }.OfType<Artifacts.ArtifactTier>().Concat(bank.MoreArtifacts)
                        .Select(t => Texts.Line("contents.artifact-of-tier", ("tier", t.Name()))).Prepend(Resources(bank.Reward))))));
                }

                break;
            case CreatureBank:
                lines.Add(Texts.Line("contents.plundered"));
                break;
            case PandorasBox box:
                if (box.IsGuarded)
                {
                    lines.Add(Guard(box.Guard));
                }

                lines.AddRange(BoxLines(box.Contents, Artifact, Stack));
                break;
            case Shrine site when ShrineRules.IsWarcry(site.Definition):
                lines.Add(Texts.Line("contents.teaches", ("lesson", WarcryLesson(site.SpellLevel))));
                break;
            case Shrine shrine when shrine.Spell is { } spell:
                lines.Add(Texts.Line("contents.teaches", ("lesson", state.Spells.TryGet(spell, out var definition) ? definition.Name : spell.Value)));
                break;
            case WitchHut hut when hut.Skills.Count > 0:
                lines.Add(Texts.Line("contents.teaches", ("lesson", hut.Skills.Select(s => BuiltInSkills.Contains(s) ? BuiltInSkills.Get(s).Name : s.Value)
                    .Aggregate((all, next) => Texts.Line("income.either", ("first", all), ("second", next))))));
                break;
            case Prison prison when prison.Hero is { } prisoner:
                lines.Add(Texts.Line("contents.prisoner", ("hero", state.HeroRoster.Contains(prisoner) ? state.HeroRoster.Get(prisoner).Name : prisoner.Value),
                    ("level", prison.Level ?? 1)));
                break;
            case Mine { Guard: { } guard }:
                lines.Add(GuardOf(guard));
                break;
            case CreatureDwelling dwelling:
                if (dwelling.Guard is { } dwellingGuard)
                {
                    lines.Add(GuardOf(dwellingGuard));
                }

                lines.Add(Texts.Line("contents.to-recruit", ("count", dwelling.Available ?? 0), ("creature", Creature(dwelling.Creature))));
                break;
            case MapGarrison garrison when !garrison.Troops.IsEmpty:
                lines.Add(Texts.Line("contents.troops", ("army", string.Join(", ", garrison.Troops.Stacks.Select(s => Stack(s.Stack))))));
                break;
        }

        return lines;
    }

    /// <summary>All calls taught by a warcry site, including those a hero may need more skill to use.</summary>
    public static string WarcryLesson(int level) => string.Join(", ", Enum.GetValues<Warcry>()
        .Where(call => PrimalFury.LevelOf(call) <= level).Select(call => call.Name()));

    /// <summary>
    /// What an arena map shows of an object on the preparation day (ADR-097, ARN-2 c), so that players plan their one day: a Pandora's Box's
    /// contents and guard, a Shrine's spell, a Witch Hut's skills, and a quest object's current stage (what it asks, what it wants, what it then takes and gives).
    /// Empty for other objects and on other days.
    /// </summary>
    public static IReadOnlyList<string> ArenaContents(GameState state, MapObject mapObject)
    {
        if (!ArenaRules.IsPreparationDay(state))
        {
            return [];
        }

        switch (mapObject)
        {
            case PandorasBox or Shrine or WitchHut:
                return Contents(state, mapObject, bankRewards: false);
            case QuestSite site when QuestRules.Current(state, site) is { Stage: var stage }:
                var lines = new List<string>();
                if (!string.IsNullOrWhiteSpace(stage.Proposal))
                {
                    lines.Add(Texts.Line("contents.quest", ("proposal", stage.Proposal.ReplaceLineEndings(" "))));
                }

                lines.Add(Texts.Line("contents.wants", ("things", MapEvents.MapEventText.Describe(stage.Requirement, state))));
                var then = MapEvents.MapEventTree.Actions(stage.Actions).Where(IsReward).Select(a => MapEvents.MapEventText.Describe(a, state)).ToList();
                lines.Add(Texts.Line("contents.then", ("things", then.Count == 0 ? Texts.Line("income.nothing") : string.Join(", ", then))));
                return lines;
            case QuestSite:
                return [Texts.Line("contents.no-quest")];
            default:
                return [];
        }

        static bool IsReward(MapEvents.EventAction action) => MapEvents.Actions.MapEventActionHandlers.For(action).IsReward;
    }

    private static IEnumerable<string> BoxLines(BoxContents contents, Func<Common.ArtifactId, string> artifact, Func<CreatureStack, string> stack)
    {
        if (contents.IsEmpty)
        {
            yield return Texts.Line("income.nothing");
            yield break;
        }

        if (!contents.Resources.IsEmpty)
        {
            yield return Resources(contents.Resources);
        }

        foreach (var (line, value) in new[]
                 {
                     (Texts.Key("contents.experience"), contents.Experience), (Texts.Key("contents.mana"), contents.Mana),
                     (Texts.Key("bonus.morale"), contents.Morale), (Texts.Key("bonus.luck"), contents.Luck),
                     (Texts.Key("bonus.attack"), contents.Attack), (Texts.Key("bonus.defense"), contents.Defense),
                     (Texts.Key("bonus.spell-power"), contents.SpellPower), (Texts.Key("bonus.knowledge"), contents.Knowledge),
                 }.Where(v => v.Item2 != 0))
        {
            yield return Texts.Line(line, ("amount", string.Create(CultureInfo.InvariantCulture, $"+{value}")));
        }

        foreach (var (skill, level) in contents.Skills.OrderBy(s => s.Key))
        {
            yield return Texts.Line("contents.skill", ("skill", BuiltInSkills.Contains(skill) ? BuiltInSkills.Get(skill).Name : skill.Value), ("level", level.Name()));
        }

        foreach (var id in contents.Artifacts)
        {
            yield return artifact(id);
        }

        if (contents.Creatures.Count > 0)
        {
            yield return Texts.Line("contents.creatures", ("army", string.Join(", ", contents.Creatures.Select(stack))));
        }
    }

    /// <summary>A resource set as "1500 gold, 5 ore"; "nothing" when empty.</summary>
    public static string Resources(ResourceSet resources)
    {
        var parts = Enum.GetValues<ResourceType>().Where(r => resources[r] != 0)
            .Select(r => Texts.Line("info.amount-of", ("amount", resources[r]), ("resource", r.NameInSentence()))).ToList();
        return parts.Count == 0 ? Texts.Line("income.nothing") : string.Join(", ", parts);
    }

    /// <summary>The town a cell belongs to: any cell of its footprint (its entrance too).</summary>
    public static Town? TownAt(GameState state, MapPosition position) =>
        state.ObjectCellAt(position)?.Object as Town ?? state.ObjectsOf<Town>().FirstOrDefault(t => t.VisitPosition == position);

    /// <summary>Whether a cell of the town (or its entrance) is in the player's sight.</summary>
    public static bool InSight(GameState state, PlayerId player, Town town) =>
        state.Fog.IsInSight(player, town.VisitPosition) || town.OccupiedCells().Any(c => state.Fog.IsInSight(player, c.Position));

    /// <summary>Whether a cell of the town (or its entrance) has been explored by the player.</summary>
    public static bool Explored(GameState state, PlayerId player, Town town) =>
        state.Fog.IsExplored(player, town.VisitPosition) || town.OccupiedCells().Any(c => state.Fog.IsExplored(player, c.Position));
}
