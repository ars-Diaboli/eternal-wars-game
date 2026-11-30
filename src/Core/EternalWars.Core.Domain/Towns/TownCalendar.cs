using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Towns;

/// <summary>
/// What the calendar does to towns and dwellings (ADR-457): at game start the map dwellings open with a week of creatures and the guilds draw
/// their spells; a week's event may halve what waits in the towns (a plague); every week the dwellings grow; at the start of the owner's turn
/// the heroes already in a town are appointed and rest there.
/// </summary>
internal sealed class TownCalendar(GameState state, IEventPublisher events, TownVisitService visits) : Turns.ITurnPhaseParticipant
{
    void Turns.ITurnPhaseParticipant.StockFirstWeek() => FillNewDwellings();

    void Turns.ITurnPhaseParticipant.ApplyWeekEvent() => ApplyPlague();

    void Turns.ITurnPhaseParticipant.StockWeek() => GrowWeekly();

    void Turns.ITurnPhaseParticipant.PrepareTurn(PlayerId player) => AppointVisitors(player);

    /// <summary>
    /// Start of the owner's turn: heroes already standing in a town (or in its garrison, ADR-112) without a governor are appointed, and a night in a
    /// town with a mage guild refills their mana.
    /// </summary>
    internal void AppointVisitors(PlayerId player)
    {
        foreach (var town in state.ObjectsById<Town>().Where(t => t.Owner == player).ToList())
        {
            foreach (var hero in new[] { TownRules.VisitingHero(state, town), town.GarrisonHero }.OfType<Hero>())
            {
                visits.AutoAppoint(town, hero);
                visits.Visit(hero, town, night: true);
            }
        }
    }

    /// <summary>
    /// Monday: every built dwelling, in towns and on the map, adds its creature's weekly growth to what is waiting (owned
    /// or not); town dwellings add the fort bonus too (<see cref="TownRules.WeeklyGrowth(GameState, Town, Creatures.CreatureDefinition, int)"/>, ADR-066) and the owner's heroes' growth artifacts
    /// (ADR-111), map dwellings do not.
    /// The week's event doubles a line's growth or stops all growth (<see cref="Turns.WeekEvent.Growth"/>, ADR-073).
    /// </summary>
    internal void GrowWeekly()
    {
        var week = state.WeekEvent;
        if (week.StopsGrowth)
        {
            return;
        }

        foreach (var dwelling in state.ObjectsById<CreatureDwelling>())
        {
            dwelling.Available = (dwelling.Available ?? 0) + week.Growth(state.Creatures, dwelling.Creature, state.Creatures.Get(dwelling.Creature).WeeklyGrowth);
            events.Publish(new DwellingCreaturesGrew(dwelling.Id, dwelling.Available.Value));
        }

        foreach (var town in state.ObjectsById<Town>())
        {
            var lines = TownRules.Lines(state, town).Where(l => town.DwellingLevel(l.Id) > 0).ToList();
            if (lines.Count == 0)
            {
                continue;
            }

            var artifacts = TownRules.ArtifactGrowthPercent(state, town);
            foreach (var line in lines)
            {
                town.SetAvailable(line.Id, town.AvailableOf(line.Id) + week.Growth(state.Creatures, line.Id, TownRules.WeeklyGrowth(state, town, line, artifacts)));
            }

            events.Publish(new TownCreaturesGrew(town.Id, new Dictionary<Common.CreatureId, int>(town.Available)));
        }
    }

    /// <summary>A plague week (ADR-073): the creatures waiting in every town's dwellings are halved, rounded down; map dwellings keep theirs.</summary>
    internal void ApplyPlague()
    {
        if (state.WeekEvent.Kind != Turns.WeekEventKind.Plague)
        {
            return;
        }

        foreach (var town in state.ObjectsOf<Town>().Where(t => t.Available.Values.Any(v => v > 0)).OrderBy(t => t.Id.Value))
        {
            foreach (var (line, count) in town.Available.ToList())
            {
                town.SetAvailable(line, count / 2);
            }

            events.Publish(new TownCreaturesGrew(town.Id, new Dictionary<Common.CreatureId, int>(town.Available)));
        }
    }

    /// <summary>Game start: a map dwelling whose waiting creatures the map did not set opens with one week of them.</summary>
    internal void FillNewDwellings()
    {
        foreach (var dwelling in state.ObjectsById<CreatureDwelling>().Where(d => d.Available is null))
        {
            dwelling.Available = state.Creatures.Get(dwelling.Creature).WeeklyGrowth;
        }
    }

    /// <summary>
    /// Game start (ADR-106, MAG-13): every town, by id, draws 3 / 3 / 2 / 2 of its school's spells per level without repeats from the game's
    /// random source; the spells the map fixes (<see cref="Town.FixedGuildSpells"/>) take their places first and the draw fills the rest from the
    /// others. Towns without a school (Stronghold, Swamp Bestiary) offer none. Then every town, by id, draws its spell buildings' spells
    /// (<see cref="Town.SchoolSpells"/>) from the same source, school by school in id order, one per level.
    /// </summary>
    internal void DrawGuilds()
    {
        var perLevel = Magic.MagicRules.GuildSpellsPerLevel;
        var towns = state.ObjectsById<Town>().ToList();
        foreach (var town in towns)
        {
            var guild = new Dictionary<int, IReadOnlyList<Common.SpellId>>();
            for (var level = 1; level <= perLevel.Count; level++)
            {
                // The map's fixed spells stay even when banned; the draw skips banned ones unless the level has no other (ADR-126).
                var all = state.Spells.Of(town.TownType, level).Select(s => s.Id).ToList();
                var drawn = town.FixedGuildSpells.Where(all.Contains).Distinct().Take(perLevel[level - 1]).ToList();
                var pool = MapBans.Allowed(all, state.Rules.Bans.BansSpell).Where(s => !drawn.Contains(s)).ToList();
                while (drawn.Count < perLevel[level - 1] && pool.Count > 0)
                {
                    var pick = state.Random.Next(pool.Count);
                    drawn.Add(pool[pick]);
                    pool.RemoveAt(pick);
                }

                if (drawn.Count > 0)
                {
                    drawn.Sort();
                    guild[level] = drawn;
                }
            }

            town.SetGuildSpells(guild);
        }

        foreach (var town in towns)
        {
            var schools = new Dictionary<string, IReadOnlyList<Common.SpellId>>(StringComparer.Ordinal);
            foreach (var school in TownRules.Buildings(state, town).TownBuildings.Select(BuiltInBuildings.SchoolOf).OfType<string>().Distinct().Order(StringComparer.Ordinal))
            {
                var spells = new List<Common.SpellId>();
                for (var level = 1; level <= perLevel.Count; level++)
                {
                    var pool = MapBans.Allowed(state.Spells.Of(school, level), s => state.Rules.Bans.BansSpell(s.Id));
                    if (pool.Count > 0)
                    {
                        spells.Add(pool[state.Random.Next(pool.Count)].Id);
                    }
                }

                schools[school] = spells;
            }

            town.SetSchoolSpells(schools);
        }
    }
}
